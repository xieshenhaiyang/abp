import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { ref, reactive } from 'vue'
import type { Message, TypingStatus, ConnectionState } from '@/types/chat'
import { useAuthStore } from '@/stores/auth'

class SignalRService {
  private connection: HubConnection | null = null
  private reconnectAttempts = 0
  private maxReconnectAttempts = 5
  private reconnectDelay = 1000

  // 响应式状态
  public connectionState = ref<ConnectionState>('Disconnected')
  public messages = reactive<Map<number, Message[]>>(new Map())
  public typingUsers = reactive<Map<number, TypingStatus[]>>(new Map())
  public onlineUsers = reactive<Set<number>>(new Set())

  // 事件回调
  private eventHandlers = {
    onMessageReceived: [] as Array<(message: Message) => void>,
    onUserOnline: [] as Array<(userId: number) => void>,
    onUserOffline: [] as Array<(userId: number) => void>,
    onTypingStart: [] as Array<(typing: TypingStatus) => void>,
    onTypingStop: [] as Array<(typing: TypingStatus) => void>,
    onError: [] as Array<(error: string) => void>
  }

  async connect(): Promise<void> {
    if (this.connection?.state === 'Connected') {
      return
    }

    const authStore = useAuthStore()
    if (!authStore.token) {
      throw new Error('No authentication token available')
    }

    try {
      this.connectionState.value = 'Connecting'
      
      this.connection = new HubConnectionBuilder()
        .withUrl(`${import.meta.env.VITE_API_URL}/chatHub`, {
          accessTokenFactory: () => authStore.token || ''
        })
        .withAutomaticReconnect({
          nextRetryDelayInMilliseconds: (retryContext) => {
            if (retryContext.previousRetryCount < this.maxReconnectAttempts) {
              return this.reconnectDelay * Math.pow(2, retryContext.previousRetryCount)
            }
            return null // 停止重连
          }
        })
        .configureLogging(LogLevel.Information)
        .build()

      // 设置事件监听
      this.setupEventListeners()

      await this.connection.start()
      this.connectionState.value = 'Connected'
      this.reconnectAttempts = 0
      
      console.log('SignalR connected successfully')
    } catch (error) {
      this.connectionState.value = 'Disconnected'
      console.error('SignalR connection failed:', error)
      throw error
    }
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      this.connectionState.value = 'Disconnecting'
      await this.connection.stop()
      this.connection = null
      this.connectionState.value = 'Disconnected'
      console.log('SignalR disconnected')
    }
  }

  private setupEventListeners(): void {
    if (!this.connection) return

    // 接收消息
    this.connection.on('ReceiveMessage', (message: Message) => {
      this.addMessageToRoom(message.chatRoomId, message)
      this.eventHandlers.onMessageReceived.forEach(handler => handler(message))
    })

    // 用户上线
    this.connection.on('UserOnline', (userId: number) => {
      this.onlineUsers.add(userId)
      this.eventHandlers.onUserOnline.forEach(handler => handler(userId))
    })

    // 用户下线
    this.connection.on('UserOffline', (userId: number) => {
      this.onlineUsers.delete(userId)
      this.eventHandlers.onUserOffline.forEach(handler => handler(userId))
    })

    // 用户开始输入
    this.connection.on('UserStartTyping', (typing: TypingStatus) => {
      const roomTyping = this.typingUsers.get(typing.chatRoomId) || []
      if (!roomTyping.find(t => t.userId === typing.userId)) {
        roomTyping.push(typing)
        this.typingUsers.set(typing.chatRoomId, roomTyping)
      }
      this.eventHandlers.onTypingStart.forEach(handler => handler(typing))
    })

    // 用户停止输入
    this.connection.on('UserStopTyping', (typing: TypingStatus) => {
      const roomTyping = this.typingUsers.get(typing.chatRoomId) || []
      const filtered = roomTyping.filter(t => t.userId !== typing.userId)
      this.typingUsers.set(typing.chatRoomId, filtered)
      this.eventHandlers.onTypingStop.forEach(handler => handler(typing))
    })

    // 消息已读状态更新
    this.connection.on('MessagesRead', (data: { userId: number, chatRoomId: number, lastMessageId: number }) => {
      // 处理消息已读状态更新逻辑
      console.log('Messages read:', data)
    })

    // 错误处理
    this.connection.on('Error', (error: string) => {
      console.error('SignalR error:', error)
      this.eventHandlers.onError.forEach(handler => handler(error))
    })

    // 连接状态变化
    this.connection.onreconnecting(() => {
      this.connectionState.value = 'Reconnecting'
      console.log('SignalR reconnecting...')
    })

    this.connection.onreconnected(() => {
      this.connectionState.value = 'Connected'
      console.log('SignalR reconnected')
    })

    this.connection.onclose(() => {
      this.connectionState.value = 'Disconnected'
      console.log('SignalR connection closed')
    })
  }

  // 发送消息
  async sendMessage(chatRoomId: number, content: string, replyToMessageId?: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      throw new Error('SignalR connection is not established')
    }

    try {
      await this.connection.invoke('SendMessage', chatRoomId, content, 1, replyToMessageId)
    } catch (error) {
      console.error('Failed to send message:', error)
      throw error
    }
  }

  // 加入聊天室
  async joinChatRoom(chatRoomId: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      throw new Error('SignalR connection is not established')
    }

    try {
      await this.connection.invoke('JoinChatRoom', chatRoomId)
    } catch (error) {
      console.error('Failed to join chat room:', error)
      throw error
    }
  }

  // 离开聊天室
  async leaveChatRoom(chatRoomId: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      return
    }

    try {
      await this.connection.invoke('LeaveChatRoom', chatRoomId)
    } catch (error) {
      console.error('Failed to leave chat room:', error)
    }
  }

  // 标记消息已读
  async markMessagesAsRead(chatRoomId: number, lastMessageId: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      return
    }

    try {
      await this.connection.invoke('MarkMessagesAsRead', chatRoomId, lastMessageId)
    } catch (error) {
      console.error('Failed to mark messages as read:', error)
    }
  }

  // 开始输入
  async startTyping(chatRoomId: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      return
    }

    try {
      await this.connection.invoke('StartTyping', chatRoomId)
    } catch (error) {
      console.error('Failed to start typing:', error)
    }
  }

  // 停止输入
  async stopTyping(chatRoomId: number): Promise<void> {
    if (this.connection?.state !== 'Connected') {
      return
    }

    try {
      await this.connection.invoke('StopTyping', chatRoomId)
    } catch (error) {
      console.error('Failed to stop typing:', error)
    }
  }

  // 添加消息到房间
  private addMessageToRoom(chatRoomId: number, message: Message): void {
    const roomMessages = this.messages.get(chatRoomId) || []
    roomMessages.push(message)
    this.messages.set(chatRoomId, roomMessages)
  }

  // 获取房间消息
  getRoomMessages(chatRoomId: number): Message[] {
    return this.messages.get(chatRoomId) || []
  }

  // 清除房间消息
  clearRoomMessages(chatRoomId: number): void {
    this.messages.delete(chatRoomId)
  }

  // 事件监听器管理
  onMessageReceived(callback: (message: Message) => void): void {
    this.eventHandlers.onMessageReceived.push(callback)
  }

  onUserOnline(callback: (userId: number) => void): void {
    this.eventHandlers.onUserOnline.push(callback)
  }

  onUserOffline(callback: (userId: number) => void): void {
    this.eventHandlers.onUserOffline.push(callback)
  }

  onTypingStart(callback: (typing: TypingStatus) => void): void {
    this.eventHandlers.onTypingStart.push(callback)
  }

  onTypingStop(callback: (typing: TypingStatus) => void): void {
    this.eventHandlers.onTypingStop.push(callback)
  }

  onError(callback: (error: string) => void): void {
    this.eventHandlers.onError.push(callback)
  }

  // 移除事件监听器
  offMessageReceived(callback: (message: Message) => void): void {
    const index = this.eventHandlers.onMessageReceived.indexOf(callback)
    if (index > -1) {
      this.eventHandlers.onMessageReceived.splice(index, 1)
    }
  }

  // 检查连接状态
  isConnected(): boolean {
    return this.connection?.state === 'Connected'
  }
}

// 创建单例实例
export const signalRService = new SignalRService()
export default signalRService