using System.ComponentModel.DataAnnotations;

namespace ChatApp.Models
{
    // 二维码登录状态枚举
    public enum QrLoginStatus
    {
        Pending = 1,    // 待扫描
        Scanned = 2,    // 已扫描，待确认
        Confirmed = 3,  // 已确认
        Cancelled = 4,  // 已取消
        Expired = 5     // 已过期
    }

    // 二维码登录会话
    public class QrLoginSession
    {
        public int Id { get; set; }
        
        [Required]
        public string Token { get; set; } = string.Empty;
        
        public QrLoginStatus Status { get; set; } = QrLoginStatus.Pending;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(5);
        
        public DateTime? ScannedAt { get; set; }
        
        public DateTime? ConfirmedAt { get; set; }
        
        public int? UserId { get; set; }
        
        public string? UserAgent { get; set; }
        
        public string? IpAddress { get; set; }
        
        // 微信相关信息
        public string? WeChatOpenId { get; set; }
        
        public string? WeChatUnionId { get; set; }
        
        // 导航属性
        public virtual User? User { get; set; }
    }

    // 微信用户信息
    public class WeChatUser
    {
        public int Id { get; set; }
        
        [Required]
        public string OpenId { get; set; } = string.Empty;
        
        public string? UnionId { get; set; }
        
        [Required]
        public string Nickname { get; set; } = string.Empty;
        
        public string? Avatar { get; set; }
        
        public int? Gender { get; set; }
        
        public string? Province { get; set; }
        
        public string? City { get; set; }
        
        public string? Country { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // 关联的系统用户ID
        public int? SystemUserId { get; set; }
        
        // 导航属性
        public virtual User? SystemUser { get; set; }
    }

    // 微信访问令牌
    public class WeChatAccessToken
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
        public string OpenId { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public string? UnionId { get; set; }
    }

    // 二维码登录请求DTO
    public class QrLoginRequestDto
    {
        public string? UserAgent { get; set; }
        public string? IpAddress { get; set; }
    }

    // 二维码登录响应DTO
    public class QrLoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string QrCodeUrl { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public int ExpiresInSeconds { get; set; }
    }

    // 二维码状态查询响应DTO
    public class QrStatusResponseDto
    {
        public QrLoginStatus Status { get; set; }
        public string? Message { get; set; }
        public DateTime? ScannedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public User? User { get; set; }
    }

    // 微信回调数据DTO
    public class WeChatCallbackDto
    {
        public string Code { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string? ErrorCode { get; set; }
        public string? ErrorDescription { get; set; }
    }

    // 微信用户信息DTO
    public class WeChatUserInfoDto
    {
        public string OpenId { get; set; } = string.Empty;
        public string? UnionId { get; set; }
        public string Nickname { get; set; } = string.Empty;
        public string? Headimgurl { get; set; }
        public int Sex { get; set; }
        public string? Province { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
    }
}