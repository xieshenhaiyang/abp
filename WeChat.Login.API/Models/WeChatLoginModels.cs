namespace WeChat.Login.API.Models
{
    /// <summary>
    /// 二维码生成请求
    /// </summary>
    public class QRCodeRequest
    {
        public string AppId { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
    }

    /// <summary>
    /// 二维码响应
    /// </summary>
    public class QRCodeResponse
    {
        public string Uuid { get; set; } = string.Empty;
        public string QRCodeUrl { get; set; } = string.Empty;
        public string QRCodeBase64 { get; set; } = string.Empty;
        public DateTime ExpireTime { get; set; }
    }

    /// <summary>
    /// 扫码状态查询响应
    /// </summary>
    public class ScanStatusResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public WeChatUserInfo? UserInfo { get; set; }
        public string? AccessToken { get; set; }
    }

    /// <summary>
    /// 微信用户信息
    /// </summary>
    public class WeChatUserInfo
    {
        public string OpenId { get; set; } = string.Empty;
        public string UnionId { get; set; } = string.Empty;
        public string NickName { get; set; } = string.Empty;
        public string HeadImgUrl { get; set; } = string.Empty;
        public int Sex { get; set; }
        public string Country { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
    }

    /// <summary>
    /// 登录会话信息
    /// </summary>
    public class LoginSession
    {
        public string Uuid { get; set; } = string.Empty;
        public LoginStatus Status { get; set; } = LoginStatus.WaitingScan;
        public DateTime CreateTime { get; set; } = DateTime.Now;
        public DateTime ExpireTime { get; set; }
        public WeChatUserInfo? UserInfo { get; set; }
        public string? AccessToken { get; set; }
    }

    /// <summary>
    /// 登录状态枚举
    /// </summary>
    public enum LoginStatus
    {
        WaitingScan = 408,    // 等待扫码
        Scanned = 201,        // 已扫码待确认
        Confirmed = 200,      // 已确认登录
        Expired = 400         // 已过期
    }

    /// <summary>
    /// 微信OAuth配置
    /// </summary>
    public class WeChatOAuthConfig
    {
        public string AppId { get; set; } = string.Empty;
        public string AppSecret { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
        public string AuthorizeUrl { get; set; } = "https://open.weixin.qq.com/connect/qrconnect";
        public string AccessTokenUrl { get; set; } = "https://api.weixin.qq.com/sns/oauth2/access_token";
        public string UserInfoUrl { get; set; } = "https://api.weixin.qq.com/sns/userinfo";
    }
}