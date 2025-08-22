// 用户类型
export interface User {
  id: number
  username: string
  email: string
  avatar?: string
  createdAt: string
  lastSeenAt: string
  isOnline: boolean
}

// 消息类型枚举
export enum MessageType {
  Text = 1,
  Image = 2,
  File = 3,
  Voice = 4,
  Video = 5,
  System = 6
}

// 聊天室类型枚举
export enum ChatRoomType {
  Private = 1,
  Group = 2
}

// 聊天室角色枚举
export enum ChatRoomRole {
  Member = 1,
  Admin = 2,
  Owner = 3
}

// 消息接口
export interface Message {
  id: number
  content: string
  type: MessageType
  createdAt: string
  isEdited: boolean
  editedAt?: string
  senderId: number
  senderName: string
  senderAvatar?: string
  chatRoomId: number
  replyToMessageId?: number
  replyToMessage?: {
    id: number
    content: string
    senderName: string
  }
}

// 聊天室接口
export interface ChatRoom {
  id: number
  name: string
  description?: string
  type: ChatRoomType
  createdAt: string
  createdById: number
  members: ChatRoomMember[]
  lastMessage?: Message
  unreadCount?: number
}

// 聊天室成员接口
export interface ChatRoomMember {
  id: number
  userId: number
  chatRoomId: number
  joinedAt: string
  role: ChatRoomRole
  lastReadAt?: string
  user: User
}

// 正在输入状态接口
export interface TypingStatus {
  userId: number
  username: string
  chatRoomId: number
}

// SignalR连接状态
export enum ConnectionState {
  Disconnected = 'Disconnected',
  Connecting = 'Connecting',
  Connected = 'Connected',
  Disconnecting = 'Disconnecting',
  Reconnecting = 'Reconnecting'
}

// API响应接口
export interface ApiResponse<T = any> {
  success: boolean
  data?: T
  message?: string
  errors?: string[]
}

// 分页接口
export interface PaginatedResult<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
  hasNextPage: boolean
  hasPreviousPage: boolean
}

// 登录请求接口
export interface LoginRequest {
  email: string
  password: string
}

// 注册请求接口
export interface RegisterRequest {
  username: string
  email: string
  password: string
  confirmPassword: string
}

// 认证响应接口
export interface AuthResponse {
  token: string
  refreshToken: string
  user: User
  expiresAt: string
}

// 发送消息请求接口
export interface SendMessageRequest {
  chatRoomId: number
  content: string
  type: MessageType
  replyToMessageId?: number
}

// 创建聊天室请求接口
export interface CreateChatRoomRequest {
  name: string
  description?: string
  type: ChatRoomType
  memberIds: number[]
}