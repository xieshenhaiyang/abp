using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using ChatApp.Models;
using ChatApp.Services;
using System.Security.Claims;
using System.Collections.Concurrent;

namespace ChatApp.Hubs
{
    [Authorize]
    public class WeChatHub : Hub
    {
        private readonly IWeChatService _weChatService;
        private readonly IUserService _userService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<WeChatHub> _logger;
        
        // 在线用户连接映射
        private static readonly ConcurrentDictionary<int, HashSet<string>> _userConnections = new();
        // 用户状态映射
        private static readonly ConcurrentDictionary<int, UserStatus> _userStatus = new();

        public WeChatHub(
            IWeChatService weChatService, 
            IUserService userService,
            INotificationService notificationService,
            ILogger<WeChatHub> logger)
        {
            _weChatService = weChatService;
            _userService = userService;
            _notificationService = notificationService;
            _logger = logger;
        }

        #region 连接管理

        public override async Task OnConnectedAsync()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId.HasValue)
                {
                    // 添加用户连接
                    _userConnections.AddOrUpdate(userId.Value, 
                        new HashSet<string> { Context.ConnectionId },
                        (key, connections) => 
                        {
                            connections.Add(Context.ConnectionId);
                            return connections;
                        });

                    // 更新用户在线状态
                    await _userService.UpdateUserConnectionAsync(userId.Value, Context.ConnectionId, true);
                    
                    // 设置用户状态为在线
                    _userStatus[userId.Value] = UserStatus.Online;

                    // 加入用户的所有聊天室
                    var userChatRooms = await _weChatService.GetUserChatRoomsAsync(userId.Value);
                    foreach (var chatRoom in userChatRooms)
                    {
                        await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{chatRoom.Id}");
                    }

                    // 通知好友用户上线
                    await NotifyFriendsUserStatusChange(userId.Value, UserStatus.Online);
                    
                    // 发送离线消息
                    await SendOfflineMessages(userId.Value);
                    
                    _logger.LogInformation($"User {userId} connected with connection {Context.ConnectionId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnConnectedAsync");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId.HasValue)
                {
                    // 移除用户连接
                    if (_userConnections.TryGetValue(userId.Value, out var connections))
                    {
                        connections.Remove(Context.ConnectionId);
                        if (connections.Count == 0)
                        {
                            _userConnections.TryRemove(userId.Value, out _);
                            _userStatus.TryRemove(userId.Value, out _);
                            
                            // 更新用户离线状态
                            await _userService.UpdateUserConnectionAsync(userId.Value, null, false);
                            
                            // 通知好友用户离线
                            await NotifyFriendsUserStatusChange(userId.Value, UserStatus.Online, false);
                        }
                    }
                    
                    _logger.LogInformation($"User {userId} disconnected");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnDisconnectedAsync");
            }

            await base.OnDisconnectedAsync(exception);
        }

        #endregion

        #region 消息处理

        // 发送文本消息
        public async Task SendTextMessage(int chatRoomId, string content, int? replyToMessageId = null)
        {
            await SendMessage(chatRoomId, content, MessageType.Text, replyToMessageId);
        }

        // 发送图片消息
        public async Task SendImageMessage(int chatRoomId, string imageUrl, int? replyToMessageId = null)
        {
            var extra = System.Text.Json.JsonSerializer.Serialize(new { imageUrl });
            await SendMessage(chatRoomId, imageUrl, MessageType.Image, replyToMessageId, extra);
        }

        // 发送语音消息
        public async Task SendVoiceMessage(int chatRoomId, string voiceUrl, int duration, int? replyToMessageId = null)
        {
            var extra = System.Text.Json.JsonSerializer.Serialize(new { voiceUrl, duration });
            await SendMessage(chatRoomId, $"[语音消息 {duration}秒]", MessageType.Voice, replyToMessageId, extra);
        }

        // 发送视频消息
        public async Task SendVideoMessage(int chatRoomId, string videoUrl, string? thumbnailUrl, int duration, int? replyToMessageId = null)
        {
            var extra = System.Text.Json.JsonSerializer.Serialize(new { videoUrl, thumbnailUrl, duration });
            await SendMessage(chatRoomId, $"[视频消息 {duration}秒]", MessageType.Video, replyToMessageId, extra);
        }

        // 发送文件消息
        public async Task SendFileMessage(int chatRoomId, string fileName, string fileUrl, long fileSize, int? replyToMessageId = null)
        {
            var extra = System.Text.Json.JsonSerializer.Serialize(new { fileName, fileUrl, fileSize });
            await SendMessage(chatRoomId, $"[文件] {fileName}", MessageType.File, replyToMessageId, extra);
        }

        // 发送位置消息
        public async Task SendLocationMessage(int chatRoomId, double latitude, double longitude, string address, int? replyToMessageId = null)
        {
            var extra = System.Text.Json.JsonSerializer.Serialize(new { latitude, longitude, address });
            await SendMessage(chatRoomId, $"[位置] {address}", MessageType.Location, replyToMessageId, extra);
        }

        // 通用发送消息方法
        private async Task SendMessage(int chatRoomId, string content, MessageType messageType, int? replyToMessageId = null, string? extra = null)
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
                if (!await _weChatService.IsUserInChatRoomAsync(userId.Value, chatRoomId))
                {
                    await Clients.Caller.SendAsync("Error", "您不在此聊天室中");
                    return;
                }

                // 创建消息
                var message = await _weChatService.CreateMessageAsync(new Message
                {
                    Content = content,
                    Type = messageType,
                    SenderId = userId.Value,
                    ChatRoomId = chatRoomId,
                    ReplyToMessageId = replyToMessageId,
                    Extra = extra
                });

                // 构建消息响应
                var messageResponse = new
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
                    Extra = message.Extra,
                    ReplyToMessage = message.ReplyToMessage != null ? new
                    {
                        Id = message.ReplyToMessage.Id,
                        Content = message.ReplyToMessage.Content,
                        SenderName = message.ReplyToMessage.Sender.Username,
                        Type = message.ReplyToMessage.Type
                    } : null
                };

                // 发送消息到聊天室所有成员
                await Clients.Group($"ChatRoom_{chatRoomId}").SendAsync("ReceiveMessage", messageResponse);

                // 发送离线推送通知
                await SendOfflinePushNotification(chatRoomId, message);

                _logger.LogInformation($"Message sent by user {userId} to chat room {chatRoomId}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                await Clients.Caller.SendAsync("Error", "发送消息失败");
            }
        }

        // 撤回消息
        public async Task RecallMessage(int messageId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    await Clients.Caller.SendAsync("Error", "用户未认证");
                    return;
                }

                var success = await _weChatService.RecallMessageAsync(messageId, userId.Value);
                if (success)
                {
                    var message = await _weChatService.GetMessageByIdAsync(messageId);
                    if (message != null)
                    {
                        await Clients.Group($"ChatRoom_{message.ChatRoomId}").SendAsync("MessageRecalled", new
                        {
                            MessageId = messageId,
                            ChatRoomId = message.ChatRoomId,
                            RecalledBy = userId.Value,
                            RecalledAt = DateTime.UtcNow
                        });
                    }
                }
                else
                {
                    await Clients.Caller.SendAsync("Error", "撤回消息失败，可能超过时间限制或无权限");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recalling message");
                await Clients.Caller.SendAsync("Error", "撤回消息失败");
            }
        }

        // 消息反应（点赞、表情等）
        public async Task ReactToMessage(int messageId, string reactionType)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                var reaction = await _weChatService.AddMessageReactionAsync(messageId, userId.Value, reactionType);
                if (reaction != null)
                {
                    var message = await _weChatService.GetMessageByIdAsync(messageId);
                    if (message != null)
                    {
                        await Clients.Group($"ChatRoom_{message.ChatRoomId}").SendAsync("MessageReactionAdded", new
                        {
                            MessageId = messageId,
                            UserId = userId.Value,
                            Username = reaction.User.Username,
                            ReactionType = reactionType,
                            CreatedAt = reaction.CreatedAt
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding message reaction");
            }
        }

        #endregion

        #region 聊天室管理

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

                if (await _weChatService.IsUserInChatRoomAsync(userId.Value, chatRoomId))
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"ChatRoom_{chatRoomId}");
                    await Clients.Caller.SendAsync("JoinedChatRoom", chatRoomId);
                    
                    // 标记消息已读
                    await _weChatService.UpdateLastReadTimeAsync(userId.Value, chatRoomId);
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

        // 创建群聊
        public async Task CreateGroupChat(string groupName, List<int> memberIds, string? description = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    await Clients.Caller.SendAsync("Error", "用户未认证");
                    return;
                }

                var chatRoom = await _weChatService.CreateGroupChatAsync(userId.Value, groupName, memberIds, description);
                if (chatRoom != null)
                {
                    // 将所有成员添加到群组
                    foreach (var memberId in memberIds.Concat(new[] { userId.Value }))
                    {
                        if (_userConnections.TryGetValue(memberId, out var connections))
                        {
                            foreach (var connectionId in connections)
                            {
                                await Groups.AddToGroupAsync(connectionId, $"ChatRoom_{chatRoom.Id}");
                            }
                        }
                    }

                    // 通知所有成员
                    await Clients.Group($"ChatRoom_{chatRoom.Id}").SendAsync("GroupChatCreated", new
                    {
                        ChatRoom = chatRoom,
                        CreatedBy = userId.Value
                    });

                    // 发送系统消息
                    var systemMessage = await _weChatService.CreateSystemMessageAsync(
                        chatRoom.Id, $"{chatRoom.CreatedBy.Username} 创建了群聊");
                    
                    await Clients.Group($"ChatRoom_{chatRoom.Id}").SendAsync("ReceiveMessage", systemMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating group chat");
                await Clients.Caller.SendAsync("Error", "创建群聊失败");
            }
        }

        #endregion

        #region 好友管理

        // 发送好友请求
        public async Task SendFriendRequest(int targetUserId, string? message = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    await Clients.Caller.SendAsync("Error", "用户未认证");
                    return;
                }

                var success = await _weChatService.SendFriendRequestAsync(userId.Value, targetUserId, message);
                if (success)
                {
                    // 通知目标用户
                    if (_userConnections.TryGetValue(targetUserId, out var connections))
                    {
                        var user = await _userService.GetUserByIdAsync(userId.Value);
                        foreach (var connectionId in connections)
                        {
                            await Clients.Client(connectionId).SendAsync("FriendRequestReceived", new
                            {
                                FromUserId = userId.Value,
                                FromUsername = user?.Username,
                                FromAvatar = user?.Avatar,
                                Message = message,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                    }

                    // 创建通知
                    await _notificationService.CreateNotificationAsync(targetUserId, NotificationType.FriendRequest,
                        "新的好友请求", $"用户 {(await _userService.GetUserByIdAsync(userId.Value))?.Username} 请求添加您为好友");

                    await Clients.Caller.SendAsync("FriendRequestSent", targetUserId);
                }
                else
                {
                    await Clients.Caller.SendAsync("Error", "发送好友请求失败");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending friend request");
                await Clients.Caller.SendAsync("Error", "发送好友请求失败");
            }
        }

        // 接受好友请求
        public async Task AcceptFriendRequest(int requesterId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                var success = await _weChatService.AcceptFriendRequestAsync(requesterId, userId.Value);
                if (success)
                {
                    // 通知请求者
                    if (_userConnections.TryGetValue(requesterId, out var connections))
                    {
                        var user = await _userService.GetUserByIdAsync(userId.Value);
                        foreach (var connectionId in connections)
                        {
                            await Clients.Client(connectionId).SendAsync("FriendRequestAccepted", new
                            {
                                UserId = userId.Value,
                                Username = user?.Username,
                                Avatar = user?.Avatar,
                                AcceptedAt = DateTime.UtcNow
                            });
                        }
                    }

                    // 创建私聊房间
                    var privateChatRoom = await _weChatService.CreatePrivateChatRoomAsync(userId.Value, requesterId);
                    
                    // 将两个用户添加到私聊房间
                    foreach (var memberId in new[] { userId.Value, requesterId })
                    {
                        if (_userConnections.TryGetValue(memberId, out var memberConnections))
                        {
                            foreach (var connectionId in memberConnections)
                            {
                                await Groups.AddToGroupAsync(connectionId, $"ChatRoom_{privateChatRoom?.Id}");
                            }
                        }
                    }

                    await Clients.Caller.SendAsync("FriendRequestProcessed", requesterId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error accepting friend request");
            }
        }

        #endregion

        #region 状态管理

        // 更新用户状态
        public async Task UpdateUserStatus(UserStatus status)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue) return;

                _userStatus[userId.Value] = status;
                await _userService.UpdateUserStatusAsync(userId.Value, status);
                
                // 通知好友状态变化
                await NotifyFriendsUserStatusChange(userId.Value, status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user status");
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

        #endregion

        #region 私有方法

        private int? GetCurrentUserId()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : null;
        }

        private async Task NotifyFriendsUserStatusChange(int userId, UserStatus status, bool isOnline = true)
        {
            try
            {
                var friends = await _weChatService.GetUserFriendsAsync(userId);
                foreach (var friend in friends)
                {
                    if (_userConnections.TryGetValue(friend.Id, out var connections))
                    {
                        var statusData = new
                        {
                            UserId = userId,
                            Status = status,
                            IsOnline = isOnline,
                            LastSeenAt = DateTime.UtcNow
                        };

                        foreach (var connectionId in connections)
                        {
                            await Clients.Client(connectionId).SendAsync(
                                isOnline ? "UserOnline" : "UserOffline", 
                                statusData);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error notifying friends user status change");
            }
        }

        private async Task SendOfflineMessages(int userId)
        {
            try
            {
                var offlineMessages = await _weChatService.GetOfflineMessagesAsync(userId);
                if (offlineMessages.Any())
                {
                    await Clients.Caller.SendAsync("OfflineMessages", offlineMessages);
                    
                    // 标记离线消息为已发送
                    await _weChatService.MarkOfflineMessagesAsSentAsync(userId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending offline messages");
            }
        }

        private async Task SendOfflinePushNotification(int chatRoomId, Message message)
        {
            try
            {
                var chatRoomMembers = await _weChatService.GetChatRoomMembersAsync(chatRoomId);
                var offlineMembers = chatRoomMembers.Where(m => 
                    m.UserId != message.SenderId && 
                    !_userConnections.ContainsKey(m.UserId)).ToList();

                foreach (var member in offlineMembers)
                {
                    // 这里可以集成推送服务（如极光推送、个推等）
                    // await _pushService.SendPushNotificationAsync(member.UserId, message);
                    
                    // 创建系统通知作为替代
                    var chatRoom = await _weChatService.GetChatRoomByIdAsync(chatRoomId);
                    var title = chatRoom?.Type == ChatRoomType.Private ? 
                        message.Sender.Username : 
                        $"{chatRoom?.Name}({message.Sender.Username})";
                    
                    var content = message.Type == MessageType.Text ? 
                        message.Content : 
                        GetMessageTypeDescription(message.Type);

                    await _notificationService.CreateNotificationAsync(
                        member.UserId, 
                        NotificationType.SystemMessage,
                        title, 
                        content);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending offline push notification");
            }
        }

        private static string GetMessageTypeDescription(MessageType messageType)
        {
            return messageType switch
            {
                MessageType.Image => "[图片]",
                MessageType.Voice => "[语音]",
                MessageType.Video => "[视频]",
                MessageType.File => "[文件]",
                MessageType.Location => "[位置]",
                MessageType.Sticker => "[表情]",
                _ => "[消息]"
            };
        }

        #endregion
    }
}