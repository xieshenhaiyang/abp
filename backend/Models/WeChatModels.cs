using System.ComponentModel.DataAnnotations;

namespace ChatApp.Models
{
    // 用户模型（扩展）
    public class User
    {
        public int Id { get; set; }
        [Required]
        public string Username { get; set; } = string.Empty;
        [Required]
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Avatar { get; set; }
        public string? WeChatId { get; set; } // 微信号
        public string? Signature { get; set; } // 个性签名
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
        public bool IsOnline { get; set; }
        public string? ConnectionId { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Online;
        
        // 隐私设置
        public bool AllowSearchByPhone { get; set; } = true;
        public bool AllowSearchByWeChatId { get; set; } = true;
        public bool AllowAddByQrCode { get; set; } = true;
        
        // 导航属性
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<ChatRoomUser> ChatRoomUsers { get; set; } = new List<ChatRoomUser>();
        public virtual ICollection<Friendship> Friendships { get; set; } = new List<Friendship>();
        public virtual ICollection<Friendship> FriendOf { get; set; } = new List<Friendship>();
        public virtual ICollection<Moment> Moments { get; set; } = new List<Moment>();
    }

    // 用户状态枚举
    public enum UserStatus
    {
        Online = 1,     // 在线
        Away = 2,       // 离开
        Busy = 3,       // 忙碌
        Invisible = 4   // 隐身
    }

    // 好友关系模型
    public class Friendship
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int FriendId { get; set; }
        public string? Alias { get; set; } // 好友备注
        public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? AcceptedAt { get; set; }
        public string? RequestMessage { get; set; } // 添加好友时的消息
        public bool IsBlocked { get; set; } = false;
        public bool IsStarred { get; set; } = false; // 是否标星好友
        
        // 导航属性
        public virtual User User { get; set; } = null!;
        public virtual User Friend { get; set; } = null!;
    }

    // 好友关系状态
    public enum FriendshipStatus
    {
        Pending = 1,    // 待确认
        Accepted = 2,   // 已接受
        Rejected = 3,   // 已拒绝
        Blocked = 4     // 已屏蔽
    }

    // 聊天室模型（扩展）
    public class ChatRoom
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Avatar { get; set; }
        public ChatRoomType Type { get; set; } = ChatRoomType.Private;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int CreatedById { get; set; }
        public bool IsActive { get; set; } = true;
        
        // 群聊设置
        public bool AllowMemberInvite { get; set; } = true; // 允许群成员邀请
        public bool AllowMemberModifyInfo { get; set; } = false; // 允许群成员修改群信息
        public bool ShowMemberNickname { get; set; } = true; // 显示群成员昵称
        public string? Notice { get; set; } // 群公告
        
        // 导航属性
        public virtual User CreatedBy { get; set; } = null!;
        public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
        public virtual ICollection<ChatRoomUser> ChatRoomUsers { get; set; } = new List<ChatRoomUser>();
    }

    // 消息模型（扩展）
    public class Message
    {
        public int Id { get; set; }
        [Required]
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; } = MessageType.Text;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        public bool IsRecalled { get; set; } = false; // 是否撤回
        public DateTime? RecalledAt { get; set; }
        
        // 外键
        public int SenderId { get; set; }
        public int ChatRoomId { get; set; }
        public int? ReplyToMessageId { get; set; }
        
        // 消息扩展信息
        public string? Extra { get; set; } // JSON格式存储额外信息（如文件信息、位置信息等）
        
        // 导航属性
        public virtual User Sender { get; set; } = null!;
        public virtual ChatRoom ChatRoom { get; set; } = null!;
        public virtual Message? ReplyToMessage { get; set; }
        public virtual ICollection<Message> Replies { get; set; } = new List<Message>();
        public virtual ICollection<MessageRead> MessageReads { get; set; } = new List<MessageRead>();
        public virtual ICollection<MessageReaction> MessageReactions { get; set; } = new List<MessageReaction>();
    }

    // 消息类型枚举（扩展）
    public enum MessageType
    {
        Text = 1,       // 文本消息
        Image = 2,      // 图片消息
        Voice = 3,      // 语音消息
        Video = 4,      // 视频消息
        File = 5,       // 文件消息
        Location = 6,   // 位置消息
        Link = 7,       // 链接消息
        Contact = 8,    // 名片消息
        System = 9,     // 系统消息
        RedPacket = 10, // 红包消息
        Transfer = 11,  // 转账消息
        Sticker = 12    // 表情包
    }

    // 消息反应（点赞、表情等）
    public class MessageReaction
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public string ReactionType { get; set; } = string.Empty; // 👍, ❤️, 😂, 😮, 😢, 😡
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // 导航属性
        public virtual Message Message { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }

    // 朋友圈模型
    public class Moment
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? Images { get; set; } // JSON格式存储图片列表
        public string? Video { get; set; }
        public string? Location { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsPrivate { get; set; } = false;
        public string? VisibleToUsers { get; set; } // JSON格式存储可见用户ID列表
        
        // 导航属性
        public virtual User User { get; set; } = null!;
        public virtual ICollection<MomentLike> MomentLikes { get; set; } = new List<MomentLike>();
        public virtual ICollection<MomentComment> MomentComments { get; set; } = new List<MomentComment>();
    }

    // 朋友圈点赞
    public class MomentLike
    {
        public int Id { get; set; }
        public int MomentId { get; set; }
        public int UserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // 导航属性
        public virtual Moment Moment { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }

    // 朋友圈评论
    public class MomentComment
    {
        public int Id { get; set; }
        public int MomentId { get; set; }
        public int UserId { get; set; }
        public string Content { get; set; } = string.Empty;
        public int? ReplyToUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // 导航属性
        public virtual Moment Moment { get; set; } = null!;
        public virtual User User { get; set; } = null!;
        public virtual User? ReplyToUser { get; set; }
    }

    // 文件信息模型
    public class FileInfo
    {
        public int Id { get; set; }
        [Required]
        public string FileName { get; set; } = string.Empty;
        [Required]
        public string FilePath { get; set; } = string.Empty;
        public string? ContentType { get; set; }
        public long FileSize { get; set; }
        public string? FileHash { get; set; } // 文件MD5哈希，用于去重
        public int UploadedById { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        
        // 图片/视频特有属性
        public int? Width { get; set; }
        public int? Height { get; set; }
        public int? Duration { get; set; } // 视频/音频时长（秒）
        public string? Thumbnail { get; set; } // 缩略图路径
        
        // 导航属性
        public virtual User UploadedBy { get; set; } = null!;
    }

    // 系统通知模型
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? Data { get; set; } // JSON格式存储额外数据
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }
        
        // 导航属性
        public virtual User User { get; set; } = null!;
    }

    // 通知类型枚举
    public enum NotificationType
    {
        FriendRequest = 1,      // 好友请求
        FriendAccepted = 2,     // 好友请求被接受
        GroupInvitation = 3,    // 群聊邀请
        GroupJoined = 4,        // 加入群聊
        SystemMessage = 5,      // 系统消息
        MomentLike = 6,         // 朋友圈点赞
        MomentComment = 7       // 朋友圈评论
    }
}