<template>
  <div class="chat-window">
    <!-- 聊天头部 -->
    <div class="chat-header">
      <div class="chat-info">
        <img 
          :src="currentChatRoom?.avatar || '/default-avatar.png'" 
          :alt="currentChatRoom?.name"
          class="chat-avatar"
        >
        <div class="chat-details">
          <h3 class="chat-name">{{ currentChatRoom?.name }}</h3>
          <span class="chat-status" v-if="currentChatRoom?.type === ChatRoomType.Private">
            {{ getOnlineStatus() }}
          </span>
          <span class="chat-members" v-else>
            {{ currentChatRoom?.members?.length }} 人
          </span>
        </div>
      </div>
      <div class="chat-actions">
        <el-button 
          :icon="Phone" 
          circle 
          @click="startVoiceCall"
          v-if="currentChatRoom?.type === ChatRoomType.Private"
        />
        <el-button 
          :icon="VideoCamera" 
          circle 
          @click="startVideoCall"
          v-if="currentChatRoom?.type === ChatRoomType.Private"
        />
        <el-button :icon="More" circle @click="showChatSettings" />
      </div>
    </div>

    <!-- 消息列表 -->
    <div class="message-list" ref="messageListRef" @scroll="handleScroll">
      <!-- 加载更多指示器 -->
      <div class="loading-more" v-if="loadingMore">
        <el-icon class="is-loading"><Loading /></el-icon>
        <span>加载更多消息...</span>
      </div>

      <!-- 消息项 -->
      <div 
        v-for="message in messages" 
        :key="message.id"
        class="message-item"
        :class="{ 'own-message': message.senderId === currentUserId }"
      >
        <!-- 时间分割线 -->
        <div class="time-divider" v-if="shouldShowTimeDivider(message)">
          {{ formatMessageTime(message.createdAt) }}
        </div>

        <div class="message-wrapper">
          <!-- 发送者头像 -->
          <img 
            :src="message.senderAvatar || '/default-avatar.png'"
            :alt="message.senderName"
            class="sender-avatar"
            v-if="message.senderId !== currentUserId"
          >

          <div class="message-content">
            <!-- 发送者姓名 -->
            <div class="sender-name" v-if="isGroupChat && message.senderId !== currentUserId">
              {{ message.senderName }}
            </div>

            <!-- 回复消息 -->
            <div class="reply-message" v-if="message.replyToMessage">
              <div class="reply-content">
                <span class="reply-sender">{{ message.replyToMessage.senderName }}:</span>
                <span class="reply-text">{{ getReplyContent(message.replyToMessage) }}</span>
              </div>
            </div>

            <!-- 消息气泡 -->
            <div 
              class="message-bubble"
              :class="getMessageBubbleClass(message)"
              @contextmenu.prevent="showMessageMenu($event, message)"
              @long-press="showMessageMenu($event, message)"
            >
              <!-- 文本消息 -->
              <div v-if="message.type === MessageType.Text" class="text-message">
                {{ message.content }}
              </div>

              <!-- 图片消息 -->
              <div v-else-if="message.type === MessageType.Image" class="image-message">
                <img 
                  :src="getImageUrl(message)" 
                  :alt="message.content"
                  class="message-image"
                  @click="previewImage(message)"
                  loading="lazy"
                >
              </div>

              <!-- 语音消息 -->
              <div v-else-if="message.type === MessageType.Voice" class="voice-message">
                <el-button 
                  :icon="isPlayingVoice(message.id) ? Pause : VideoPlay"
                  circle
                  size="small"
                  @click="toggleVoicePlay(message)"
                />
                <div class="voice-duration">{{ getVoiceDuration(message) }}″</div>
                <div class="voice-waveform">
                  <div class="wave" v-for="i in 5" :key="i"></div>
                </div>
              </div>

              <!-- 视频消息 -->
              <div v-else-if="message.type === MessageType.Video" class="video-message">
                <div class="video-thumbnail" @click="playVideo(message)">
                  <img :src="getVideoThumbnail(message)" alt="视频缩略图">
                  <div class="play-button">
                    <el-icon><VideoPlay /></el-icon>
                  </div>
                  <div class="video-duration">{{ getVideoDuration(message) }}</div>
                </div>
              </div>

              <!-- 文件消息 -->
              <div v-else-if="message.type === MessageType.File" class="file-message">
                <div class="file-icon">
                  <el-icon><Document /></el-icon>
                </div>
                <div class="file-info">
                  <div class="file-name">{{ getFileName(message) }}</div>
                  <div class="file-size">{{ getFileSize(message) }}</div>
                </div>
                <el-button size="small" @click="downloadFile(message)">下载</el-button>
              </div>

              <!-- 位置消息 -->
              <div v-else-if="message.type === MessageType.Location" class="location-message">
                <div class="location-preview" @click="showLocationDetail(message)">
                  <el-icon><Location /></el-icon>
                  <div class="location-info">
                    <div class="location-name">{{ getLocationName(message) }}</div>
                    <div class="location-address">{{ getLocationAddress(message) }}</div>
                  </div>
                </div>
              </div>

              <!-- 系统消息 -->
              <div v-else-if="message.type === MessageType.System" class="system-message">
                {{ message.content }}
              </div>
            </div>

            <!-- 消息状态 -->
            <div class="message-status" v-if="message.senderId === currentUserId">
              <el-icon v-if="message.status === 'sending'" class="is-loading"><Loading /></el-icon>
              <el-icon v-else-if="message.status === 'sent'"><Check /></el-icon>
              <el-icon v-else-if="message.status === 'delivered'" class="delivered"><Check /></el-icon>
              <el-icon v-else-if="message.status === 'read'" class="read"><Check /></el-icon>
              <el-icon v-else-if="message.status === 'failed'" class="failed"><Close /></el-icon>
            </div>

            <!-- 消息反应 -->
            <div class="message-reactions" v-if="message.reactions && message.reactions.length > 0">
              <span 
                v-for="reaction in getGroupedReactions(message.reactions)" 
                :key="reaction.type"
                class="reaction-item"
                @click="toggleReaction(message, reaction.type)"
              >
                {{ reaction.type }} {{ reaction.count }}
              </span>
            </div>
          </div>

          <!-- 自己的头像 -->
          <img 
            :src="currentUser?.avatar || '/default-avatar.png'"
            :alt="currentUser?.username"
            class="sender-avatar own-avatar"
            v-if="message.senderId === currentUserId"
          >
        </div>
      </div>

      <!-- 正在输入指示器 -->
      <div class="typing-indicator" v-if="typingUsers.length > 0">
        <div class="typing-animation">
          <span></span>
          <span></span>
          <span></span>
        </div>
        <span class="typing-text">
          {{ getTypingText() }}
        </span>
      </div>
    </div>

    <!-- 消息输入区域 -->
    <div class="message-input-area">
      <!-- 回复预览 -->
      <div class="reply-preview" v-if="replyingTo">
        <div class="reply-info">
          <span class="reply-label">回复 {{ replyingTo.senderName }}:</span>
          <span class="reply-content">{{ getReplyContent(replyingTo) }}</span>
        </div>
        <el-button :icon="Close" text @click="cancelReply" />
      </div>

      <!-- 输入工具栏 -->
      <div class="input-toolbar">
        <el-button :icon="Microphone" circle @click="startVoiceRecord" />
        <el-button :icon="Picture" circle @click="selectImage" />
        <el-button :icon="Camera" circle @click="takePhoto" />
        <el-button :icon="Folder" circle @click="selectFile" />
        <el-button :icon="Location" circle @click="shareLocation" />
      </div>

      <!-- 文本输入框 -->
      <div class="text-input-container">
        <el-input
          v-model="inputMessage"
          type="textarea"
          :rows="1"
          :autosize="{ minRows: 1, maxRows: 4 }"
          placeholder="输入消息..."
          @keydown.enter.exact.prevent="sendMessage"
          @keydown.enter.shift.exact="addNewLine"
          @input="handleInputChange"
          @focus="handleInputFocus"
          @blur="handleInputBlur"
          ref="messageInputRef"
        />
        <el-button 
          type="primary" 
          :icon="Position"
          @click="sendMessage"
          :disabled="!inputMessage.trim()"
          class="send-button"
        >
          发送
        </el-button>
      </div>
    </div>

    <!-- 消息右键菜单 -->
    <el-dropdown
      ref="messageMenuRef"
      trigger="contextmenu"
      @command="handleMessageMenuCommand"
    >
      <span></span>
      <template #dropdown>
        <el-dropdown-menu>
          <el-dropdown-item command="copy">复制</el-dropdown-item>
          <el-dropdown-item command="reply">回复</el-dropdown-item>
          <el-dropdown-item command="forward">转发</el-dropdown-item>
          <el-dropdown-item command="recall" v-if="canRecallMessage(selectedMessage)">撤回</el-dropdown-item>
          <el-dropdown-item command="delete" divided>删除</el-dropdown-item>
        </el-dropdown-menu>
      </template>
    </el-dropdown>

    <!-- 隐藏的文件输入 -->
    <input
      type="file"
      ref="imageInputRef"
      accept="image/*"
      @change="handleImageSelect"
      style="display: none"
    >
    <input
      type="file"
      ref="fileInputRef"
      @change="handleFileSelect"
      style="display: none"
    >
  </div>
</template>

<script setup lang="ts">
import { ref, computed, watch, nextTick, onMounted, onUnmounted } from 'vue'
import { 
  Phone, VideoCamera, More, Loading, VideoPlay, Pause, 
  Document, Location, Check, Close, Microphone, Picture, 
  Camera, Folder, Position 
} from '@element-plus/icons-vue'
import type { 
  Message, ChatRoom, User, MessageType, ChatRoomType, 
  TypingStatus 
} from '@/types/chat'
import { useAuthStore } from '@/stores/auth'
import { useChatStore } from '@/stores/chat'
import { signalRService } from '@/services/signalr'

// Props
interface Props {
  chatRoom?: ChatRoom
  messages: Message[]
  typingUsers: TypingStatus[]
}

const props = defineProps<Props>()

// Emits
const emit = defineEmits<{
  sendMessage: [content: string, type: MessageType, replyToId?: number]
  loadMoreMessages: []
  startVoiceCall: [userId: number]
  startVideoCall: [userId: number]
  showChatSettings: []
}>()

// Stores
const authStore = useAuthStore()
const chatStore = useChatStore()

// Refs
const messageListRef = ref<HTMLElement>()
const messageInputRef = ref()
const messageMenuRef = ref()
const imageInputRef = ref<HTMLInputElement>()
const fileInputRef = ref<HTMLInputElement>()

// Reactive data
const inputMessage = ref('')
const replyingTo = ref<Message>()
const selectedMessage = ref<Message>()
const loadingMore = ref(false)
const isTyping = ref(false)
const typingTimer = ref<NodeJS.Timeout>()
const playingVoiceId = ref<number>()

// Computed
const currentUser = computed(() => authStore.user)
const currentUserId = computed(() => authStore.user?.id)
const currentChatRoom = computed(() => props.chatRoom)
const isGroupChat = computed(() => props.chatRoom?.type === ChatRoomType.Group)

// Methods
const sendMessage = async () => {
  if (!inputMessage.value.trim()) return

  const content = inputMessage.value.trim()
  const replyToId = replyingTo.value?.id

  emit('sendMessage', content, MessageType.Text, replyToId)
  
  inputMessage.value = ''
  replyingTo.value = undefined
  stopTyping()
}

const addNewLine = () => {
  inputMessage.value += '\n'
}

const handleInputChange = () => {
  if (!isTyping.value) {
    startTyping()
  }
  
  // 重置输入计时器
  if (typingTimer.value) {
    clearTimeout(typingTimer.value)
  }
  
  typingTimer.value = setTimeout(() => {
    stopTyping()
  }, 3000)
}

const handleInputFocus = () => {
  if (props.chatRoom) {
    signalRService.joinChatRoom(props.chatRoom.id)
  }
}

const handleInputBlur = () => {
  stopTyping()
}

const startTyping = async () => {
  if (props.chatRoom && !isTyping.value) {
    isTyping.value = true
    await signalRService.startTyping(props.chatRoom.id)
  }
}

const stopTyping = async () => {
  if (props.chatRoom && isTyping.value) {
    isTyping.value = false
    if (typingTimer.value) {
      clearTimeout(typingTimer.value)
    }
    await signalRService.stopTyping(props.chatRoom.id)
  }
}

const handleScroll = (e: Event) => {
  const target = e.target as HTMLElement
  if (target.scrollTop === 0 && !loadingMore.value) {
    loadMoreMessages()
  }
}

const loadMoreMessages = () => {
  if (!loadingMore.value) {
    loadingMore.value = true
    emit('loadMoreMessages')
    setTimeout(() => {
      loadingMore.value = false
    }, 1000)
  }
}

const scrollToBottom = (smooth = true) => {
  nextTick(() => {
    if (messageListRef.value) {
      messageListRef.value.scrollTo({
        top: messageListRef.value.scrollHeight,
        behavior: smooth ? 'smooth' : 'auto'
      })
    }
  })
}

const shouldShowTimeDivider = (message: Message) => {
  // 实现时间分割线逻辑
  return false // 简化实现
}

const formatMessageTime = (time: string) => {
  return new Date(time).toLocaleTimeString('zh-CN', {
    hour: '2-digit',
    minute: '2-digit'
  })
}

const getOnlineStatus = () => {
  if (!props.chatRoom || props.chatRoom.type !== ChatRoomType.Private) return ''
  
  const friend = props.chatRoom.members.find(m => m.userId !== currentUserId.value)
  return friend?.user.isOnline ? '在线' : '离线'
}

const getMessageBubbleClass = (message: Message) => {
  const classes = []
  
  if (message.senderId === currentUserId.value) {
    classes.push('own-bubble')
  } else {
    classes.push('other-bubble')
  }
  
  if (message.type !== MessageType.Text) {
    classes.push('media-bubble')
  }
  
  return classes
}

const showMessageMenu = (event: MouseEvent, message: Message) => {
  selectedMessage.value = message
  // 显示右键菜单逻辑
}

const handleMessageMenuCommand = (command: string) => {
  if (!selectedMessage.value) return
  
  switch (command) {
    case 'copy':
      copyMessage(selectedMessage.value)
      break
    case 'reply':
      replyToMessage(selectedMessage.value)
      break
    case 'forward':
      forwardMessage(selectedMessage.value)
      break
    case 'recall':
      recallMessage(selectedMessage.value)
      break
    case 'delete':
      deleteMessage(selectedMessage.value)
      break
  }
}

const copyMessage = (message: Message) => {
  if (message.type === MessageType.Text) {
    navigator.clipboard.writeText(message.content)
  }
}

const replyToMessage = (message: Message) => {
  replyingTo.value = message
  messageInputRef.value?.focus()
}

const cancelReply = () => {
  replyingTo.value = undefined
}

const recallMessage = async (message: Message) => {
  if (canRecallMessage(message)) {
    await signalRService.recallMessage(message.id)
  }
}

const canRecallMessage = (message: Message) => {
  if (message.senderId !== currentUserId.value) return false
  
  const now = new Date().getTime()
  const messageTime = new Date(message.createdAt).getTime()
  const timeDiff = now - messageTime
  
  return timeDiff <= 2 * 60 * 1000 // 2分钟内可以撤回
}

const toggleReaction = async (message: Message, reactionType: string) => {
  await signalRService.reactToMessage(message.id, reactionType)
}

const getGroupedReactions = (reactions: any[]) => {
  const grouped = reactions.reduce((acc, reaction) => {
    if (!acc[reaction.type]) {
      acc[reaction.type] = { type: reaction.type, count: 0, users: [] }
    }
    acc[reaction.type].count++
    acc[reaction.type].users.push(reaction.user)
    return acc
  }, {})
  
  return Object.values(grouped)
}

const selectImage = () => {
  imageInputRef.value?.click()
}

const selectFile = () => {
  fileInputRef.value?.click()
}

const handleImageSelect = (event: Event) => {
  const target = event.target as HTMLInputElement
  const file = target.files?.[0]
  if (file) {
    uploadAndSendImage(file)
  }
}

const handleFileSelect = (event: Event) => {
  const target = event.target as HTMLInputElement
  const file = target.files?.[0]
  if (file) {
    uploadAndSendFile(file)
  }
}

const uploadAndSendImage = async (file: File) => {
  // 实现图片上传逻辑
  console.log('Upload image:', file)
}

const uploadAndSendFile = async (file: File) => {
  // 实现文件上传逻辑
  console.log('Upload file:', file)
}

const getTypingText = () => {
  const users = props.typingUsers.filter(u => u.userId !== currentUserId.value)
  if (users.length === 0) return ''
  
  if (users.length === 1) {
    return `${users[0].username} 正在输入...`
  } else {
    return `${users.length} 人正在输入...`
  }
}

const getReplyContent = (message: Message) => {
  switch (message.type) {
    case MessageType.Text:
      return message.content
    case MessageType.Image:
      return '[图片]'
    case MessageType.Voice:
      return '[语音]'
    case MessageType.Video:
      return '[视频]'
    case MessageType.File:
      return '[文件]'
    case MessageType.Location:
      return '[位置]'
    default:
      return '[消息]'
  }
}

// 媒体消息处理方法
const getImageUrl = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.imageUrl || message.content
}

const getVoiceDuration = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.duration || 0
}

const isPlayingVoice = (messageId: number) => {
  return playingVoiceId.value === messageId
}

const toggleVoicePlay = (message: Message) => {
  // 实现语音播放逻辑
}

const getVideoThumbnail = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.thumbnailUrl || '/default-video-thumbnail.png'
}

const getVideoDuration = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.duration || 0
}

const playVideo = (message: Message) => {
  // 实现视频播放逻辑
}

const getFileName = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.fileName || message.content
}

const getFileSize = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  const size = extra.fileSize || 0
  return formatFileSize(size)
}

const formatFileSize = (bytes: number) => {
  if (bytes === 0) return '0 B'
  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

const downloadFile = (message: Message) => {
  // 实现文件下载逻辑
}

const getLocationName = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.address || message.content
}

const getLocationAddress = (message: Message) => {
  const extra = message.extra ? JSON.parse(message.extra) : {}
  return extra.address || ''
}

const showLocationDetail = (message: Message) => {
  // 实现位置详情显示逻辑
}

// Lifecycle
watch(() => props.messages, () => {
  scrollToBottom()
}, { deep: true })

onMounted(() => {
  scrollToBottom(false)
})

onUnmounted(() => {
  stopTyping()
})
</script>

<style scoped lang="scss">
.chat-window {
  display: flex;
  flex-direction: column;
  height: 100%;
  background: #f5f5f5;
}

.chat-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 16px;
  background: white;
  border-bottom: 1px solid #e0e0e0;

  .chat-info {
    display: flex;
    align-items: center;
    
    .chat-avatar {
      width: 40px;
      height: 40px;
      border-radius: 50%;
      margin-right: 12px;
    }
    
    .chat-details {
      .chat-name {
        margin: 0;
        font-size: 16px;
        font-weight: 500;
        color: #333;
      }
      
      .chat-status,
      .chat-members {
        font-size: 12px;
        color: #999;
      }
    }
  }
  
  .chat-actions {
    display: flex;
    gap: 8px;
  }
}

.message-list {
  flex: 1;
  overflow-y: auto;
  padding: 16px;
  
  .loading-more {
    display: flex;
    justify-content: center;
    align-items: center;
    gap: 8px;
    padding: 16px;
    color: #999;
    font-size: 14px;
  }
  
  .message-item {
    margin-bottom: 16px;
    
    .time-divider {
      text-align: center;
      margin: 16px 0;
      font-size: 12px;
      color: #999;
    }
    
    .message-wrapper {
      display: flex;
      align-items: flex-end;
      gap: 8px;
      
      .sender-avatar {
        width: 36px;
        height: 36px;
        border-radius: 50%;
        flex-shrink: 0;
      }
      
      .message-content {
        max-width: 70%;
        
        .sender-name {
          font-size: 12px;
          color: #999;
          margin-bottom: 4px;
        }
        
        .reply-message {
          background: rgba(0, 0, 0, 0.05);
          border-radius: 8px;
          padding: 8px;
          margin-bottom: 4px;
          font-size: 12px;
          
          .reply-sender {
            color: #007AFF;
            font-weight: 500;
          }
          
          .reply-text {
            color: #666;
          }
        }
        
        .message-bubble {
          padding: 12px 16px;
          border-radius: 18px;
          word-wrap: break-word;
          position: relative;
          
          &.other-bubble {
            background: white;
            color: #333;
          }
          
          &.own-bubble {
            background: #007AFF;
            color: white;
          }
          
          &.media-bubble {
            padding: 4px;
          }
          
          .text-message {
            line-height: 1.4;
          }
          
          .image-message {
            .message-image {
              max-width: 200px;
              max-height: 200px;
              border-radius: 12px;
              cursor: pointer;
            }
          }
          
          .voice-message {
            display: flex;
            align-items: center;
            gap: 8px;
            min-width: 120px;
            
            .voice-duration {
              font-size: 12px;
            }
            
            .voice-waveform {
              display: flex;
              gap: 2px;
              
              .wave {
                width: 2px;
                height: 12px;
                background: currentColor;
                opacity: 0.6;
                animation: wave 1s infinite ease-in-out;
                
                &:nth-child(2) { animation-delay: 0.1s; }
                &:nth-child(3) { animation-delay: 0.2s; }
                &:nth-child(4) { animation-delay: 0.3s; }
                &:nth-child(5) { animation-delay: 0.4s; }
              }
            }
          }
          
          .video-message {
            .video-thumbnail {
              position: relative;
              cursor: pointer;
              
              img {
                width: 200px;
                height: 150px;
                object-fit: cover;
                border-radius: 12px;
              }
              
              .play-button {
                position: absolute;
                top: 50%;
                left: 50%;
                transform: translate(-50%, -50%);
                width: 48px;
                height: 48px;
                background: rgba(0, 0, 0, 0.6);
                border-radius: 50%;
                display: flex;
                align-items: center;
                justify-content: center;
                color: white;
              }
              
              .video-duration {
                position: absolute;
                bottom: 8px;
                right: 8px;
                background: rgba(0, 0, 0, 0.6);
                color: white;
                padding: 2px 6px;
                border-radius: 4px;
                font-size: 12px;
              }
            }
          }
          
          .file-message {
            display: flex;
            align-items: center;
            gap: 12px;
            min-width: 200px;
            
            .file-icon {
              font-size: 32px;
              color: #007AFF;
            }
            
            .file-info {
              flex: 1;
              
              .file-name {
                font-weight: 500;
                margin-bottom: 4px;
              }
              
              .file-size {
                font-size: 12px;
                color: #999;
              }
            }
          }
          
          .location-message {
            .location-preview {
              display: flex;
              align-items: center;
              gap: 12px;
              cursor: pointer;
              min-width: 200px;
              
              .location-info {
                .location-name {
                  font-weight: 500;
                  margin-bottom: 4px;
                }
                
                .location-address {
                  font-size: 12px;
                  color: #999;
                }
              }
            }
          }
          
          .system-message {
            background: rgba(0, 0, 0, 0.05) !important;
            color: #666 !important;
            text-align: center;
            font-size: 12px;
          }
        }
        
        .message-status {
          display: flex;
          justify-content: flex-end;
          margin-top: 4px;
          
          .el-icon {
            font-size: 12px;
            color: #999;
            
            &.delivered {
              color: #007AFF;
            }
            
            &.read {
              color: #34C759;
            }
            
            &.failed {
              color: #FF3B30;
            }
          }
        }
        
        .message-reactions {
          display: flex;
          flex-wrap: wrap;
          gap: 4px;
          margin-top: 4px;
          
          .reaction-item {
            background: rgba(0, 0, 0, 0.05);
            border-radius: 12px;
            padding: 2px 8px;
            font-size: 12px;
            cursor: pointer;
            
            &:hover {
              background: rgba(0, 0, 0, 0.1);
            }
          }
        }
      }
    }
    
    &.own-message {
      .message-wrapper {
        flex-direction: row-reverse;
        
        .message-content {
          align-items: flex-end;
        }
      }
    }
  }
  
  .typing-indicator {
    display: flex;
    align-items: center;
    gap: 8px;
    padding: 8px 16px;
    
    .typing-animation {
      display: flex;
      gap: 2px;
      
      span {
        width: 6px;
        height: 6px;
        background: #999;
        border-radius: 50%;
        animation: typing 1.4s infinite ease-in-out;
        
        &:nth-child(1) { animation-delay: 0s; }
        &:nth-child(2) { animation-delay: 0.2s; }
        &:nth-child(3) { animation-delay: 0.4s; }
      }
    }
    
    .typing-text {
      font-size: 12px;
      color: #999;
    }
  }
}

.message-input-area {
  background: white;
  border-top: 1px solid #e0e0e0;
  
  .reply-preview {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 8px 16px;
    background: rgba(0, 122, 255, 0.1);
    border-left: 3px solid #007AFF;
    
    .reply-info {
      .reply-label {
        font-size: 12px;
        color: #007AFF;
        font-weight: 500;
      }
      
      .reply-content {
        font-size: 12px;
        color: #666;
        margin-left: 8px;
      }
    }
  }
  
  .input-toolbar {
    display: flex;
    gap: 8px;
    padding: 8px 16px;
    border-bottom: 1px solid #f0f0f0;
  }
  
  .text-input-container {
    display: flex;
    align-items: flex-end;
    gap: 8px;
    padding: 12px 16px;
    
    .el-textarea {
      flex: 1;
    }
    
    .send-button {
      flex-shrink: 0;
    }
  }
}

@keyframes wave {
  0%, 40%, 100% {
    transform: scaleY(0.4);
  }
  20% {
    transform: scaleY(1);
  }
}

@keyframes typing {
  0%, 60%, 100% {
    transform: translateY(0);
  }
  30% {
    transform: translateY(-10px);
  }
}
</style>