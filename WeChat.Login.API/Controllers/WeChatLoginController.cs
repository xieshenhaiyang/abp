using Microsoft.AspNetCore.Mvc;
using WeChat.Login.API.Models;
using WeChat.Login.API.Services;

namespace WeChat.Login.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeChatLoginController : ControllerBase
    {
        private readonly IWeChatLoginService _weChatLoginService;
        private readonly ILogger<WeChatLoginController> _logger;

        public WeChatLoginController(
            IWeChatLoginService weChatLoginService,
            ILogger<WeChatLoginController> logger)
        {
            _weChatLoginService = weChatLoginService;
            _logger = logger;
        }

        /// <summary>
        /// 生成微信登录二维码
        /// </summary>
        /// <returns>二维码信息</returns>
        [HttpPost("qrcode")]
        public async Task<ActionResult<QRCodeResponse>> GenerateQRCode()
        {
            try
            {
                var result = await _weChatLoginService.GenerateQRCodeAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "生成二维码失败");
                return StatusCode(500, new { message = "生成二维码失败", error = ex.Message });
            }
        }

        /// <summary>
        /// 查询扫码状态
        /// </summary>
        /// <param name="uuid">二维码UUID</param>
        /// <returns>扫码状态</returns>
        [HttpGet("status/{uuid}")]
        public async Task<ActionResult<ScanStatusResponse>> GetScanStatus(string uuid)
        {
            try
            {
                if (string.IsNullOrEmpty(uuid))
                {
                    return BadRequest(new { message = "UUID不能为空" });
                }

                var result = await _weChatLoginService.GetScanStatusAsync(uuid);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "查询扫码状态失败, UUID: {uuid}", uuid);
                return StatusCode(500, new { message = "查询扫码状态失败", error = ex.Message });
            }
        }

        /// <summary>
        /// 微信授权回调接口
        /// </summary>
        /// <param name="code">授权码</param>
        /// <param name="state">状态参数（UUID）</param>
        /// <returns>处理结果</returns>
        [HttpGet("callback")]
        public async Task<IActionResult> WeChatCallback([FromQuery] string code, [FromQuery] string state)
        {
            try
            {
                if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
                {
                    _logger.LogWarning("微信回调参数缺失, code: {code}, state: {state}", code, state);
                    return BadRequest("参数缺失");
                }

                var success = await _weChatLoginService.HandleWeChatCallbackAsync(code, state);
                
                if (success)
                {
                    // 返回登录成功页面或重定向到前端页面
                    return Content(@"
                        <html>
                        <head><title>登录成功</title></head>
                        <body>
                            <div style='text-align: center; margin-top: 100px; font-family: Arial, sans-serif;'>
                                <h2>🎉 登录成功！</h2>
                                <p>您可以关闭此页面，返回应用继续使用。</p>
                                <script>
                                    // 可以通过postMessage通知父页面登录成功
                                    if (window.opener) {
                                        window.opener.postMessage('wechat_login_success', '*');
                                        window.close();
                                    }
                                </script>
                            </div>
                        </body>
                        </html>", "text/html");
                }
                else
                {
                    return BadRequest("登录失败");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理微信回调失败");
                return StatusCode(500, "处理回调失败");
            }
        }

        /// <summary>
        /// 刷新二维码
        /// </summary>
        /// <returns>新的二维码信息</returns>
        [HttpPost("refresh")]
        public async Task<ActionResult<QRCodeResponse>> RefreshQRCode()
        {
            try
            {
                var result = await _weChatLoginService.GenerateQRCodeAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "刷新二维码失败");
                return StatusCode(500, new { message = "刷新二维码失败", error = ex.Message });
            }
        }

        /// <summary>
        /// 验证登录状态
        /// </summary>
        /// <param name="token">访问令牌</param>
        /// <returns>用户信息</returns>
        [HttpPost("verify")]
        public async Task<ActionResult> VerifyToken([FromBody] VerifyTokenRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Token))
                {
                    return BadRequest(new { message = "Token不能为空" });
                }

                // 这里应该验证JWT令牌的有效性
                // 简化实现，实际项目中需要完善JWT验证逻辑
                var isValid = await VerifyJwtTokenAsync(request.Token);
                
                if (isValid)
                {
                    return Ok(new { valid = true, message = "Token有效" });
                }
                else
                {
                    return Unauthorized(new { valid = false, message = "Token无效或已过期" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "验证Token失败");
                return StatusCode(500, new { message = "验证Token失败", error = ex.Message });
            }
        }

        /// <summary>
        /// 验证JWT令牌（简化版本）
        /// </summary>
        private async Task<bool> VerifyJwtTokenAsync(string token)
        {
            try
            {
                // 简化的Token验证，实际项目中应使用JWT库进行验证
                var bytes = Convert.FromBase64String(token);
                var json = System.Text.Encoding.UTF8.GetString(bytes);
                var tokenData = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(json);
                
                if (tokenData?.exp != null)
                {
                    var expTime = DateTimeOffset.FromUnixTimeSeconds((long)tokenData.exp);
                    return expTime > DateTimeOffset.UtcNow;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// 验证Token请求
    /// </summary>
    public class VerifyTokenRequest
    {
        public string Token { get; set; } = string.Empty;
    }
}