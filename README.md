# 微信扫码登录实现方案

基于Vue3 + TypeScript + .NET Core 8的微信扫码登录完整实现方案。

## 📋 目录结构

```
/workspace/
├── WeChat.Login.API/           # .NET Core 8 后端API
│   ├── Controllers/            # API控制器
│   ├── Models/                # 数据模型
│   ├── Services/              # 业务服务
│   ├── Program.cs             # 应用程序入口
│   ├── appsettings.json       # 配置文件
│   └── WeChat.Login.API.csproj # 项目文件
└── vue-wechat-login/          # Vue3前端项目
    ├── src/
    │   ├── components/        # Vue组件
    │   ├── composables/       # Composition API
    │   ├── types/             # TypeScript类型定义
    │   ├── App.vue            # 主应用组件
    │   └── main.ts            # 应用入口
    ├── package.json           # 依赖配置
    ├── vite.config.ts         # Vite配置
    └── tsconfig.json          # TypeScript配置
```

## 🚀 快速开始

### 1. 微信开放平台配置

#### 1.1 注册微信开放平台账号
1. 访问 [微信开放平台](https://open.weixin.qq.com/)
2. 注册开发者账号并完成认证
3. 创建网站应用

#### 1.2 获取AppID和AppSecret
1. 在微信开放平台创建应用后，获取AppID和AppSecret
2. 配置授权回调域名（如：`yourdomain.com`）

### 2. 后端配置（.NET Core 8）

#### 2.1 安装依赖
```bash
cd WeChat.Login.API
dotnet restore
```

#### 2.2 配置appsettings.json
```json
{
  "WeChatOAuth": {
    "AppId": "your_actual_wechat_appid",
    "AppSecret": "your_actual_wechat_appsecret",
    "RedirectUri": "https://yourdomain.com/api/WeChatLogin/callback"
  }
}
```

#### 2.3 运行后端服务
```bash
dotnet run
```
服务将启动在 `https://localhost:7001`

### 3. 前端配置（Vue3 + TypeScript）

#### 3.1 安装依赖
```bash
cd vue-wechat-login
npm install
```

#### 3.2 配置API地址
在 `src/App.vue` 中修改API地址：
```typescript
const apiBaseUrl = ref('https://yourdomain.com/api/WeChatLogin');
```

#### 3.3 运行前端项目
```bash
npm run dev
```
应用将启动在 `http://localhost:3000`

## 🔧 核心功能

### 后端API接口

| 接口 | 方法 | 描述 |
|------|------|------|
| `/api/WeChatLogin/qrcode` | POST | 生成登录二维码 |
| `/api/WeChatLogin/status/{uuid}` | GET | 查询扫码状态 |
| `/api/WeChatLogin/callback` | GET | 微信授权回调 |
| `/api/WeChatLogin/refresh` | POST | 刷新二维码 |
| `/api/WeChatLogin/verify` | POST | 验证登录令牌 |

### 前端组件

#### WeChatLogin组件属性
```typescript
interface Props {
  apiBaseUrl?: string;  // API服务地址
  autoStart?: boolean;  // 是否自动开始
}
```

#### 组件事件
```typescript
const emit = defineEmits<{
  loginSuccess: [userInfo: WeChatUserInfo, accessToken: string];
  loginError: [error: string];
  logout: [];
}>();
```

## 📱 使用流程

### 1. 扫码登录流程

1. **生成二维码**：用户访问登录页面，系统生成唯一UUID和二维码
2. **前端轮询**：浏览器每2秒轮询一次扫码状态
3. **用户扫码**：用户使用微信扫描二维码
4. **状态更新**：系统检测到扫码，显示用户头像等待确认
5. **用户确认**：用户在微信中确认登录
6. **登录成功**：系统获取用户信息，生成访问令牌，完成登录

### 2. 状态码说明

| 状态码 | 含义 | 处理方式 |
|--------|------|----------|
| 408 | 等待扫码 | 继续轮询 |
| 201 | 已扫码待确认 | 显示用户信息，继续轮询 |
| 200 | 登录成功 | 停止轮询，保存用户信息 |
| 400 | 二维码过期 | 提示用户刷新二维码 |

## 🔒 安全考虑

### 1. HTTPS部署
- 生产环境必须使用HTTPS
- 微信回调域名必须支持HTTPS

### 2. Token安全
- 使用JWT或其他安全的令牌机制
- 设置合理的过期时间
- 实现令牌刷新机制

### 3. CORS配置
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVue", policy =>
    {
        policy.WithOrigins("https://yourdomain.com")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});
```

### 4. 数据验证
- 验证所有输入参数
- 防止CSRF攻击
- 实现请求频率限制

## 🚀 生产环境部署

### 1. 后端部署

#### 使用Docker部署
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WeChat.Login.API.csproj", "."]
RUN dotnet restore
COPY . .
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "WeChat.Login.API.dll"]
```

#### 使用IIS部署
1. 发布项目：`dotnet publish -c Release`
2. 配置IIS站点
3. 设置应用程序池为.NET Core

### 2. 前端部署

#### 构建生产版本
```bash
npm run build
```

#### 部署到Nginx
```nginx
server {
    listen 80;
    server_name yourdomain.com;
    
    location / {
        root /var/www/vue-wechat-login/dist;
        index index.html;
        try_files $uri $uri/ /index.html;
    }
    
    location /api/ {
        proxy_pass https://api.yourdomain.com;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
    }
}
```

## 🛠️ 开发调试

### 1. 本地开发环境

#### 使用ngrok进行内网穿透
```bash
# 安装ngrok
npm install -g ngrok

# 启动内网穿透
ngrok http 7001
```

#### 配置微信开放平台
将ngrok提供的HTTPS地址配置为微信回调域名。

### 2. 调试技巧

#### 后端日志
```csharp
_logger.LogInformation("生成二维码成功, UUID: {uuid}", uuid);
_logger.LogError(ex, "处理微信回调失败");
```

#### 前端调试
```typescript
// 在浏览器控制台查看状态
console.log('当前扫码状态:', scanStatus.value);
console.log('用户信息:', userInfo.value);
```

## 📚 扩展功能

### 1. 数据持久化
- 使用Redis存储登录会话
- 实现用户信息数据库存储
- 添加登录历史记录

### 2. 多端支持
- 移动端适配
- 小程序登录
- APP内嵌登录

### 3. 高级功能
- 二维码自定义样式
- 登录统计分析
- 多语言支持

## ❓ 常见问题

### Q: 二维码生成失败？
A: 检查微信开放平台配置，确保AppID和AppSecret正确。

### Q: 扫码后没有反应？
A: 检查回调域名配置，确保域名与实际部署地址一致。

### Q: 轮询请求过多？
A: 可以调整轮询间隔，或使用WebSocket实现实时通信。

### Q: 生产环境CORS错误？
A: 检查CORS配置，确保允许的域名正确。

## 📄 许可证

MIT License

## 🤝 贡献

欢迎提交Issue和Pull Request来改进这个项目。

## 📞 支持

如有问题，请提交Issue或联系开发者。
