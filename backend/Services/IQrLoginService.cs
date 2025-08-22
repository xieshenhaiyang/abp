using ChatApp.Models;

namespace ChatApp.Services
{
    public interface IQrLoginService
    {
        // 二维码会话管理
        Task<QrLoginResponseDto> GenerateQrCodeAsync(QrLoginRequestDto request);
        Task<QrStatusResponseDto> GetQrStatusAsync(string token);
        Task<bool> UpdateQrStatusAsync(string token, QrLoginStatus status, int? userId = null);
        Task<bool> ExpireQrCodeAsync(string token);
        Task CleanupExpiredSessionsAsync();

        // 微信相关
        string GetWeChatAuthUrl(string state);
        Task<WeChatAccessToken?> GetAccessTokenAsync(string code);
        Task<WeChatUserInfoDto?> GetWeChatUserInfoAsync(string accessToken, string openId);
        Task<WeChatUser> CreateOrUpdateWeChatUserAsync(WeChatUserInfoDto userInfo);
        
        // 用户绑定
        Task<User> BindWeChatUserAsync(WeChatUser weChatUser);
        Task<User?> GetUserByWeChatOpenIdAsync(string openId);
        
        // 回调处理
        Task<QrStatusResponseDto> HandleWeChatCallbackAsync(WeChatCallbackDto callback);
    }

    public interface IWeChatApiService
    {
        Task<WeChatAccessToken?> GetAccessTokenAsync(string code);
        Task<WeChatUserInfoDto?> GetUserInfoAsync(string accessToken, string openId);
        Task<bool> RefreshAccessTokenAsync(string refreshToken);
    }

    public interface IQrCodeService
    {
        byte[] GenerateQrCode(string content, int size = 200);
        string GenerateQrCodeBase64(string content, int size = 200);
        Task<string> SaveQrCodeImageAsync(string content, int size = 200);
    }
}