using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QRCoder;
using System.Collections.Concurrent;
using System.Text;
using WeChat.Login.API.Models;

namespace WeChat.Login.API.Services
{
    public interface IWeChatLoginService
    {
        Task<QRCodeResponse> GenerateQRCodeAsync();
        Task<ScanStatusResponse> GetScanStatusAsync(string uuid);
        Task<bool> HandleWeChatCallbackAsync(string code, string state);
        Task<WeChatUserInfo?> GetUserInfoAsync(string accessToken, string openId);
    }

    public class WeChatLoginService : IWeChatLoginService
    {
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly WeChatOAuthConfig _config;
        private readonly ILogger<WeChatLoginService> _logger;
        
        // 使用内存缓存存储登录会话（生产环境建议使用Redis）
        private readonly ConcurrentDictionary<string, LoginSession> _loginSessions = new();

        public WeChatLoginService(
            IMemoryCache cache,
            IHttpClientFactory httpClientFactory,
            IOptions<WeChatOAuthConfig> config,
            ILogger<WeChatLoginService> logger)
        {
            _cache = cache;
            _httpClientFactory = httpClientFactory;
            _config = config.Value;
            _logger = logger;
        }

        /// <summary>
        /// 生成登录二维码
        /// </summary>
        public async Task<QRCodeResponse> GenerateQRCodeAsync()
        {
            try
            {
                // 生成唯一UUID
                var uuid = Guid.NewGuid().ToString("N");
                var expireTime = DateTime.Now.AddMinutes(5); // 5分钟过期

                // 创建登录会话
                var session = new LoginSession
                {
                    Uuid = uuid,
                    Status = LoginStatus.WaitingScan,
                    CreateTime = DateTime.Now,
                    ExpireTime = expireTime
                };

                // 存储会话信息
                _loginSessions.TryAdd(uuid, session);
                
                // 设置缓存过期时间
                _cache.Set($"login_session_{uuid}", session, TimeSpan.FromMinutes(5));

                // 构建微信授权URL
                var redirectUri = Uri.EscapeDataString(_config.RedirectUri);
                var qrCodeUrl = $"{_config.AuthorizeUrl}?appid={_config.AppId}&redirect_uri={redirectUri}&response_type=code&scope=snsapi_login&state={uuid}#wechat_redirect";

                // 生成二维码图片
                var qrCodeBase64 = await GenerateQRCodeImageAsync(qrCodeUrl);

                return new QRCodeResponse
                {
                    Uuid = uuid,
                    QRCodeUrl = qrCodeUrl,
                    QRCodeBase64 = qrCodeBase64,
                    ExpireTime = expireTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成二维码失败");
                throw;
            }
        }

        /// <summary>
        /// 获取扫码状态
        /// </summary>
        public async Task<ScanStatusResponse> GetScanStatusAsync(string uuid)
        {
            try
            {
                // 从缓存获取会话信息
                if (!_loginSessions.TryGetValue(uuid, out var session))
                {
                    return new ScanStatusResponse
                    {
                        StatusCode = (int)LoginStatus.Expired,
                        Message = "会话不存在或已过期"
                    };
                }

                // 检查是否过期
                if (DateTime.Now > session.ExpireTime)
                {
                    session.Status = LoginStatus.Expired;
                    _loginSessions.TryRemove(uuid, out _);
                    _cache.Remove($"login_session_{uuid}");

                    return new ScanStatusResponse
                    {
                        StatusCode = (int)LoginStatus.Expired,
                        Message = "二维码已过期"
                    };
                }

                return new ScanStatusResponse
                {
                    StatusCode = (int)session.Status,
                    Message = GetStatusMessage(session.Status),
                    UserInfo = session.UserInfo,
                    AccessToken = session.AccessToken
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取扫码状态失败, UUID: {uuid}", uuid);
                throw;
            }
        }

        /// <summary>
        /// 处理微信回调
        /// </summary>
        public async Task<bool> HandleWeChatCallbackAsync(string code, string state)
        {
            try
            {
                // 验证state参数（UUID）
                if (!_loginSessions.TryGetValue(state, out var session))
                {
                    _logger.LogWarning("无效的state参数: {state}", state);
                    return false;
                }

                // 获取访问令牌
                var tokenResponse = await GetAccessTokenAsync(code);
                if (tokenResponse == null)
                {
                    _logger.LogError("获取访问令牌失败");
                    return false;
                }

                // 获取用户信息
                var userInfo = await GetUserInfoAsync(tokenResponse.AccessToken, tokenResponse.OpenId);
                if (userInfo == null)
                {
                    _logger.LogError("获取用户信息失败");
                    return false;
                }

                // 更新会话状态
                session.Status = LoginStatus.Confirmed;
                session.UserInfo = userInfo;
                session.AccessToken = GenerateJwtToken(userInfo); // 生成JWT令牌

                _loginSessions.TryUpdate(state, session, session);
                _cache.Set($"login_session_{state}", session, TimeSpan.FromMinutes(30));

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理微信回调失败");
                return false;
            }
        }

        /// <summary>
        /// 获取微信用户信息
        /// </summary>
        public async Task<WeChatUserInfo?> GetUserInfoAsync(string accessToken, string openId)
        {
            try
            {
                using var httpClient = _httpClientFactory.CreateClient();
                var url = $"{_config.UserInfoUrl}?access_token={accessToken}&openid={openId}";
                
                var response = await httpClient.GetStringAsync(url);
                var userInfo = JsonConvert.DeserializeObject<WeChatUserInfo>(response);
                
                return userInfo;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取用户信息失败");
                return null;
            }
        }

        /// <summary>
        /// 获取访问令牌
        /// </summary>
        private async Task<AccessTokenResponse?> GetAccessTokenAsync(string code)
        {
            try
            {
                using var httpClient = _httpClientFactory.CreateClient();
                var url = $"{_config.AccessTokenUrl}?appid={_config.AppId}&secret={_config.AppSecret}&code={code}&grant_type=authorization_code";
                
                var response = await httpClient.GetStringAsync(url);
                var tokenResponse = JsonConvert.DeserializeObject<AccessTokenResponse>(response);
                
                return tokenResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取访问令牌失败");
                return null;
            }
        }

        /// <summary>
        /// 生成二维码图片
        /// </summary>
        private async Task<string> GenerateQRCodeImageAsync(string content)
        {
            return await Task.Run(() =>
            {
                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrCodeData);
                var qrCodeBytes = qrCode.GetGraphic(20);
                return Convert.ToBase64String(qrCodeBytes);
            });
        }

        /// <summary>
        /// 生成JWT令牌（简化版本，生产环境需要完善）
        /// </summary>
        private string GenerateJwtToken(WeChatUserInfo userInfo)
        {
            // 这里应该使用JWT库生成真正的JWT令牌
            // 为了简化，这里返回一个Base64编码的用户信息
            var tokenData = new
            {
                openId = userInfo.OpenId,
                nickName = userInfo.NickName,
                headImgUrl = userInfo.HeadImgUrl,
                exp = DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds()
            };
            
            var json = JsonConvert.SerializeObject(tokenData);
            var bytes = Encoding.UTF8.GetBytes(json);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// 获取状态消息
        /// </summary>
        private string GetStatusMessage(LoginStatus status)
        {
            return status switch
            {
                LoginStatus.WaitingScan => "等待扫码",
                LoginStatus.Scanned => "已扫码，请在手机上确认",
                LoginStatus.Confirmed => "登录成功",
                LoginStatus.Expired => "二维码已过期",
                _ => "未知状态"
            };
        }
    }

    /// <summary>
    /// 访问令牌响应
    /// </summary>
    public class AccessTokenResponse
    {
        [JsonProperty("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonProperty("openid")]
        public string OpenId { get; set; } = string.Empty;

        [JsonProperty("scope")]
        public string Scope { get; set; } = string.Empty;

        [JsonProperty("unionid")]
        public string UnionId { get; set; } = string.Empty;
    }
}