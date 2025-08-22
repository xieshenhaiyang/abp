using System.ComponentModel.DataAnnotations;

namespace ChatApp.Models
{
    // 用户模型
    public class User
    {
        public int Id { get; set; }
        [Required]
        public string Username { get; set; } = string.Empty;
        [Required]
        public string Email { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
        public bool IsOnline { get; set; }
        public string? ConnectionId { get; set; }
        
        // 导航属性
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<ChatRoomUser> ChatRoomUsers { get; set; } = new List<ChatRoomUser>();
    }

    // 聊天室模型
    public class ChatRoom
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ChatRoomType Type { get; set; } = ChatRoomType.Private;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int CreatedById { get; set; }
        
        // 导航属性
        public virtual User CreatedBy { get; set; } = null!;
        public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
        public virtual ICollection<ChatRoomUser> ChatRoomUsers { get; set; } = new List<ChatRoomUser>();
    }

    // 消息模型
    public class Message
    {
        public int Id { get; set; }
        [Required]
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; } = MessageType.Text;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        
        // 外键
        public int SenderId { get; set; }
        public int ChatRoomId { get; set; }
        public int? ReplyToMessageId { get; set; }
        
        // 导航属性
        public virtual User Sender { get; set; } = null!;
        public virtual ChatRoom ChatRoom { get; set; } = null!;
        public virtual Message? ReplyToMessage { get; set; }
        public virtual ICollection<Message> Replies { get; set; } = new List<Message>();
        public virtual ICollection<MessageRead> MessageReads { get; set; } = new List<MessageRead>();
    }

    // 聊天室用户关联
    public class ChatRoomUser
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ChatRoomId { get; set; }
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
        public ChatRoomRole Role { get; set; } = ChatRoomRole.Member;
        public DateTime? LastReadAt { get; set; }
        
        // 导航属性
        public virtual User User { get; set; } = null!;
        public virtual ChatRoom ChatRoom { get; set; } = null!;
    }

    // 消息已读状态
    public class MessageRead
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public DateTime ReadAt { get; set; } = DateTime.UtcNow;
        
        // 导航属性
        public virtual Message Message { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }

    // 枚举定义
    public enum ChatRoomType
    {
        Private = 1,    // 私聊
        Group = 2       // 群聊
    }

    public enum MessageType
    {
        Text = 1,       // 文本消息
        Image = 2,      // 图片消息
        File = 3,       // 文件消息
        Voice = 4,      // 语音消息
        Video = 5,      // 视频消息
        System = 6      // 系统消息
    }

    public enum ChatRoomRole
    {
        Member = 1,     // 普通成员
        Admin = 2,      // 管理员
        Owner = 3       // 群主
    }
}