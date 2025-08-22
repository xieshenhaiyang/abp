using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using ChatApp.Models;
using ChatApp.Services;
using System.Security.Claims;

namespace ChatApp.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IChatService _chatService;
        private readonly IUserService _userService;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(IChatService chatService, IUserService userService, ILogger<ChatHub> logger)
        {
            _chatService = chatService;
            _userService = userService;
            _logger = logger;
        }

        // 连接时处理
        public override async Task OnConnectedAsync()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId.HasValue)
                {
                    // 更新用户在线状态和连接ID
                    await _userService.UpdateUserConnectionAsync(userId.Value, Context.ConnectionId, true);
                    
                    // 加入用户的所有聊天室
                    var userChatRooms = await _chatService.GetUserChatRoomsAsync(userId.Value);
                    foreach (var chatRoom in userChatRooms)
                    {
                        await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{chatRoom.Id}");
                    }

                    // 通知好友用户上线
                    await NotifyFriendsUserOnline(userId.Value);
                    
                    _logger.LogInformation($"User {userId} connected with connection {Context.ConnectionId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnConnectedAsync");
            }

            await base.OnConnectedAsync();
        }

        // 断开连接时处理
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId.HasValue)
                {
                    // 更新用户离线状态
                    await _userService.UpdateUserConnectionAsync(userId.Value, null, false);
                    
                    // 通知好友用户离线
                    await NotifyFriendsUserOffline(userId.Value);
                    
                    _logger.LogInformation($"User {userId} disconnected");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnDisconnectedAsync");
            }

            await base.OnDisconnectedAsync(exception);
        }

        // 发送消息
        public async Task SendMessage(int chatRoomId, string content, MessageType messageType = MessageType.Text, int? replyToMessageId = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    await Clients.Caller.SendAsync("Error", "用户未认证");
                    return;
                }

                // 验证用户是否在聊天室中
                if (!await _chatService.IsUserInChatRoomAsync(userId.Value, chatRoomId))
                {
                    await Clients.Caller.SendAsync("Error", "您不在此聊天室中");
                    return;
                }

                // 创建消息
                var message = await _chatService.CreateMessageAsync(new Message
                {
                    Content = content,
                    Type = messageType,
                    SenderId = userId.Value,
                    ChatRoomId = chatRoomId,
                    ReplyToMessageId = replyToMessageId
                });

                // 发送消息到聊天室所有成员
                await Clients.Group($"ChatRoom_{chatRoomId}").SendAsync("ReceiveMessage", new
                {
                    Id = message.Id,
                    Content = message.Content,
                    Type = message.Type,
                    CreatedAt = message.CreatedAt,
                    SenderId = message.SenderId,
                    SenderName = message.Sender.Username,
                    SenderAvatar = message.Sender.Avatar,
                    ChatRoomId = message.ChatRoomId,
                    ReplyToMessageId = message.ReplyToMessageId,
                    ReplyToMessage = message.ReplyToMessage != null ? new
                    {
                        Id = message.ReplyToMessage.Id,
                        Content = message.ReplyToMessage.Content,
                        SenderName = message.ReplyToMessage.Sender.Username
                    } : null
                });

                _logger.LogInformation($"Message sent by user {userId} to chat room {chatRoomId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                await Clients.Caller.SendAsync("Error", "发送消息失败");
            }
        }

        // 加入聊天室
        public async Task JoinChatRoom(int chatRoomId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    await Clients.Caller.SendAsync("Error", "用户未认证");
                    return;
                }

                if (await _chatService.IsUserInChatRoomAsync(userId.Value, chatRoomId))
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{chatRoomId}");
                    await Clients.Caller.SendAsync("JoinedChatRoom", chatRoomId);
                }
                else
                {
                    await Clients.Caller.SendAsync("Error", "您不在此聊天室中");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining chat room");
                await Clients.Caller.SendAsync("Error", "加入聊天室失败");
            }
        }

        // 离开聊天室
        public async Task LeaveChatRoom(int chatRoomId)
        {
            try
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ChatRoom_{chatRoomId}");
                await Clients.Caller.SendAsync("LeftChatRoom", chatRoomId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving chat room");
            }
        }

        // 标记消息已读
        public async Task MarkMessagesAsRead(int chatRoomId, int lastMessageId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                await _chatService.MarkMessagesAsReadAsync(userId.Value, chatRoomId, lastMessageId);
                
                // 通知其他用户消息已读状态更新
                await Clients.Group($"ChatRoom_{chatRoomId}").SendAsync("MessagesRead", new
                {
                    UserId = userId.Value,
                    ChatRoomId = chatRoomId,
                    LastMessageId = lastMessageId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking messages as read");
            }
        }

        // 正在输入状态
        public async Task StartTyping(int chatRoomId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                var user = await _userService.GetUserByIdAsync(userId.Value);
                if (user != null)
                {
                    await Clients.Group($"ChatRoom_{chatRoomId}").SendAsync("UserStartTyping", new
                    {
                        UserId = userId.Value,
                        Username = user.Username,
                        ChatRoomId = chatRoomId
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in StartTyping");
            }
        }

        // 停止输入状态
        public async Task StopTyping(int chatRoomId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                await Clients.Group($"ChatRoom_{chatRoomId}").SendAsync("UserStopTyping", new
                {
                    UserId = userId.Value,
                    ChatRoomId = chatRoomId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in StopTyping");
            }
        }

        // 私有方法
        private int? GetCurrentUserId()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : null;
        }

        private async Task NotifyFriendsUserOnline(int userId)
        {
            try
            {
                var userChatRooms = await _chatService.GetUserChatRoomsAsync(userId);
                foreach (var chatRoom in userChatRooms.Where(c => c.Type == ChatRoomType.Private))
                {
                    await Clients.Group($"ChatRoom_{chatRoom.Id}").SendAsync("UserOnline", userId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error notifying friends user online");
            }
        }

        private async Task NotifyFriendsUserOffline(int userId)
        {
            try
            {
                var userChatRooms = await _chatService.GetUserChatRoomsAsync(userId);
                foreach (var chatRoom in userChatRooms.Where(c => c.Type == ChatRoomType.Private))
                {
                    await Clients.Group($"ChatRoom_{chatRoom.Id}").SendAsync("UserOffline", userId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error notifying friends user offline");
            }
        }
    }
}