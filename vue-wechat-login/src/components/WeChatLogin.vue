<template>
  <div class="wechat-login">
    <div class="login-container">
      <div class="login-header">
        <h2>微信扫码登录</h2>
        <p>请使用微信扫描下方二维码</p>
      </div>

      <!-- 加载状态 -->
      <div v-if="isLoading" class="loading-container">
        <div class="spinner"></div>
        <p>正在生成二维码...</p>
      </div>

      <!-- 二维码显示区域 -->
      <div v-else-if="qrCodeData && !isLoggedIn" class="qrcode-container">
        <!-- 二维码图片 -->
        <div class="qrcode-wrapper" :class="{ 'expired': isExpired, 'scanned': isScanned }">
          <img 
            :src="`data:image/png;base64,${qrCodeData.qrCodeBase64}`" 
            alt="微信登录二维码"
            class="qrcode-image"
          />
          
          <!-- 过期遮罩 -->
          <div v-if="isExpired" class="expired-overlay">
            <div class="expired-content">
              <i class="icon-expired">⚠️</i>
              <p>二维码已过期</p>
              <button @click="refreshQRCode" class="refresh-btn">点击刷新</button>
            </div>
          </div>
        </div>

        <!-- 状态信息 -->
        <div class="status-info">
          <div v-if="isWaitingScan" class="status waiting">
            <i class="icon">📱</i>
            <p>请使用微信扫描二维码</p>
          </div>
          
          <div v-else-if="isScanned && userInfo" class="status scanned">
            <div class="user-preview">
              <img :src="userInfo.headImgUrl" :alt="userInfo.nickName" class="avatar" />
              <div class="user-info">
                <p class="nickname">{{ userInfo.nickName }}</p>
                <p class="confirm-text">请在手机上确认登录</p>
              </div>
            </div>
          </div>
          
          <div v-else-if="error" class="status error">
            <i class="icon">❌</i>
            <p>{{ error }}</p>
          </div>
        </div>

        <!-- 操作按钮 -->
        <div class="actions">
          <button @click="refreshQRCode" class="refresh-button" :disabled="isLoading">
            <i class="icon">🔄</i>
            刷新二维码
          </button>
        </div>
      </div>

      <!-- 登录成功状态 -->
      <div v-else-if="isLoggedIn && userInfo" class="success-container">
        <div class="success-content">
          <i class="icon-success">✅</i>
          <h3>登录成功！</h3>
          <div class="user-card">
            <img :src="userInfo.headImgUrl" :alt="userInfo.nickName" class="user-avatar" />
            <div class="user-details">
              <p class="user-nickname">{{ userInfo.nickName }}</p>
              <p class="user-location">{{ userInfo.country }} {{ userInfo.province }} {{ userInfo.city }}</p>
            </div>
          </div>
          <div class="success-actions">
            <button @click="handleContinue" class="continue-btn">继续使用</button>
            <button @click="handleLogout" class="logout-btn">退出登录</button>
          </div>
        </div>
      </div>

      <!-- 错误状态 -->
      <div v-else-if="error" class="error-container">
        <i class="icon-error">❌</i>
        <p>{{ error }}</p>
        <button @click="handleRetry" class="retry-btn">重试</button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, watch } from 'vue';
import { useWeChatLogin } from '@/composables/useWeChatLogin';

// 定义事件
const emit = defineEmits<{
  loginSuccess: [userInfo: any, accessToken: string];
  loginError: [error: string];
  logout: [];
}>();

// 定义属性
interface Props {
  apiBaseUrl?: string;
  autoStart?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  apiBaseUrl: 'https://localhost:7001/api/WeChatLogin',
  autoStart: true,
});

// 使用微信登录 composable
const {
  isLoading,
  qrCodeData,
  scanStatus,
  userInfo,
  accessToken,
  error,
  isLoggedIn,
  isScanned,
  isExpired,
  isWaitingScan,
  generateQRCode,
  refreshQRCode,
  logout,
  restoreLoginState,
  updateComputedStates
} = useWeChatLogin({
  apiBaseUrl: props.apiBaseUrl
});

// 监听状态变化
watch([scanStatus, userInfo, accessToken], () => {
  updateComputedStates();
});

// 监听登录成功
watch([isLoggedIn, userInfo, accessToken], ([loggedIn, user, token]) => {
  if (loggedIn && user && token) {
    emit('loginSuccess', user, token);
  }
});

// 监听错误
watch(error, (newError) => {
  if (newError) {
    emit('loginError', newError);
  }
});

// 处理继续使用
const handleContinue = () => {
  // 可以关闭登录弹窗或跳转到主页面
  console.log('用户选择继续使用');
};

// 处理登出
const handleLogout = () => {
  logout();
  emit('logout');
};

// 处理重试
const handleRetry = () => {
  generateQRCode();
};

// 组件挂载时的处理
onMounted(async () => {
  // 尝试恢复登录状态
  const restored = await restoreLoginState();
  
  if (!restored && props.autoStart) {
    // 如果没有恢复成功且设置了自动开始，则生成二维码
    await generateQRCode();
  }
});
</script>

<style scoped>
.wechat-login {
  display: flex;
  justify-content: center;
  align-items: center;
  min-height: 100vh;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.login-container {
  background: white;
  border-radius: 16px;
  padding: 40px;
  box-shadow: 0 20px 40px rgba(0, 0, 0, 0.1);
  text-align: center;
  max-width: 400px;
  width: 100%;
  margin: 20px;
}

.login-header {
  margin-bottom: 30px;
}

.login-header h2 {
  color: #333;
  margin: 0 0 8px 0;
  font-size: 24px;
  font-weight: 600;
}

.login-header p {
  color: #666;
  margin: 0;
  font-size: 14px;
}

/* 加载状态 */
.loading-container {
  padding: 40px 0;
}

.spinner {
  width: 40px;
  height: 40px;
  border: 3px solid #f3f3f3;
  border-top: 3px solid #07c160;
  border-radius: 50%;
  animation: spin 1s linear infinite;
  margin: 0 auto 16px;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

/* 二维码容器 */
.qrcode-container {
  display: flex;
  flex-direction: column;
  align-items: center;
}

.qrcode-wrapper {
  position: relative;
  margin-bottom: 20px;
  border-radius: 12px;
  overflow: hidden;
  transition: all 0.3s ease;
}

.qrcode-wrapper.expired {
  opacity: 0.6;
}

.qrcode-wrapper.scanned {
  border: 3px solid #07c160;
}

.qrcode-image {
  width: 200px;
  height: 200px;
  display: block;
}

.expired-overlay {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.8);
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
}

.expired-content {
  text-align: center;
}

.icon-expired {
  font-size: 24px;
  margin-bottom: 8px;
  display: block;
}

.refresh-btn {
  background: #07c160;
  color: white;
  border: none;
  padding: 8px 16px;
  border-radius: 6px;
  cursor: pointer;
  font-size: 12px;
  margin-top: 8px;
}

.refresh-btn:hover {
  background: #06ad56;
}

/* 状态信息 */
.status {
  margin-bottom: 20px;
}

.status.waiting {
  color: #666;
}

.status.scanned {
  color: #07c160;
}

.status.error {
  color: #e74c3c;
}

.status .icon {
  font-size: 20px;
  margin-bottom: 8px;
  display: block;
}

.user-preview {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 12px;
}

.avatar {
  width: 40px;
  height: 40px;
  border-radius: 50%;
}

.user-info {
  text-align: left;
}

.nickname {
  font-weight: 600;
  margin: 0 0 4px 0;
  color: #333;
}

.confirm-text {
  margin: 0;
  font-size: 12px;
  color: #666;
}

/* 操作按钮 */
.actions {
  margin-top: 20px;
}

.refresh-button {
  background: #f8f9fa;
  border: 1px solid #e9ecef;
  color: #666;
  padding: 12px 20px;
  border-radius: 8px;
  cursor: pointer;
  font-size: 14px;
  transition: all 0.3s ease;
  display: flex;
  align-items: center;
  gap: 8px;
  margin: 0 auto;
}

.refresh-button:hover {
  background: #e9ecef;
  border-color: #dee2e6;
}

.refresh-button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

/* 成功状态 */
.success-container {
  padding: 40px 0;
}

.icon-success {
  font-size: 48px;
  margin-bottom: 16px;
  display: block;
}

.success-container h3 {
  color: #07c160;
  margin: 0 0 24px 0;
  font-size: 20px;
}

.user-card {
  background: #f8f9fa;
  border-radius: 12px;
  padding: 20px;
  margin-bottom: 24px;
  display: flex;
  align-items: center;
  gap: 16px;
}

.user-avatar {
  width: 60px;
  height: 60px;
  border-radius: 50%;
}

.user-details {
  text-align: left;
  flex: 1;
}

.user-nickname {
  font-size: 18px;
  font-weight: 600;
  margin: 0 0 4px 0;
  color: #333;
}

.user-location {
  font-size: 14px;
  color: #666;
  margin: 0;
}

.success-actions {
  display: flex;
  gap: 12px;
  justify-content: center;
}

.continue-btn {
  background: #07c160;
  color: white;
  border: none;
  padding: 12px 24px;
  border-radius: 8px;
  cursor: pointer;
  font-size: 14px;
  font-weight: 500;
}

.continue-btn:hover {
  background: #06ad56;
}

.logout-btn {
  background: transparent;
  color: #666;
  border: 1px solid #e9ecef;
  padding: 12px 24px;
  border-radius: 8px;
  cursor: pointer;
  font-size: 14px;
}

.logout-btn:hover {
  background: #f8f9fa;
}

/* 错误状态 */
.error-container {
  padding: 40px 0;
  color: #e74c3c;
}

.icon-error {
  font-size: 48px;
  margin-bottom: 16px;
  display: block;
}

.retry-btn {
  background: #e74c3c;
  color: white;
  border: none;
  padding: 12px 24px;
  border-radius: 8px;
  cursor: pointer;
  font-size: 14px;
  margin-top: 16px;
}

.retry-btn:hover {
  background: #c0392b;
}

/* 响应式设计 */
@media (max-width: 480px) {
  .login-container {
    padding: 30px 20px;
    margin: 10px;
  }
  
  .qrcode-image {
    width: 180px;
    height: 180px;
  }
  
  .user-card {
    flex-direction: column;
    text-align: center;
  }
  
  .user-details {
    text-align: center;
  }
  
  .success-actions {
    flex-direction: column;
  }
}
</style>