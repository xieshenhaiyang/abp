using WeChat.Login.API.Models;
using WeChat.Login.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 添加内存缓存
builder.Services.AddMemoryCache();

// 添加HTTP客户端
builder.Services.AddHttpClient();

// 配置微信OAuth设置
builder.Services.Configure<WeChatOAuthConfig>(
    builder.Configuration.GetSection("WeChatOAuth"));

// 注册微信登录服务
builder.Services.AddScoped<IWeChatLoginService, WeChatLoginService>();

// 添加CORS支持
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVue", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173", "http://localhost:8080")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// 添加日志
builder.Services.AddLogging();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// 启用CORS
app.UseCors("AllowVue");

app.UseAuthorization();

app.MapControllers();

app.Run();