import { ref, reactive, onUnmounted } from 'vue';
import axios from 'axios';
import type {
  QRCodeResponse,
  ScanStatusResponse,
  WeChatUserInfo,
  LoginStatus,
  WeChatLoginConfig,
  LoginResult
} from '@/types/wechat';

const defaultConfig: WeChatLoginConfig = {
  apiBaseUrl: 'https://localhost:7001/api/WeChatLogin',
  pollInterval: 2000, // 2秒轮询一次
  maxPollTimes: 150   // 最多轮询150次（5分钟）
};

export function useWeChatLogin(config: Partial<WeChatLoginConfig> = {}) {
  const finalConfig = { ...defaultConfig, ...config };
  
  // 响应式状态
  const isLoading = ref(false);
  const qrCodeData = ref<QRCodeResponse | null>(null);
  const scanStatus = ref<ScanStatusResponse | null>(null);
  const userInfo = ref<WeChatUserInfo | null>(null);
  const accessToken = ref<string | null>(null);
  const error = ref<string | null>(null);
  
  // 轮询相关
  let pollTimer: NodeJS.Timeout | null = null;
  let pollCount = 0;
  
  // 创建axios实例
  const api = axios.create({
    baseURL: finalConfig.apiBaseUrl,
    timeout: 10000,
  });

  /**
   * 生成二维码
   */
  const generateQRCode = async (): Promise<boolean> => {
    try {
      isLoading.value = true;
      error.value = null;
      
      const response = await api.post<QRCodeResponse>('/qrcode');
      qrCodeData.value = response.data;
      
      // 开始轮询扫码状态
      startPolling();
      
      return true;
    } catch (err: any) {
      error.value = err.response?.data?.message || '生成二维码失败';
      console.error('生成二维码失败:', err);
      return false;
    } finally {
      isLoading.value = false;
    }
  };

  /**
   * 开始轮询扫码状态
   */
  const startPolling = () => {
    if (!qrCodeData.value?.uuid) return;
    
    pollCount = 0;
    stopPolling(); // 确保之前的轮询已停止
    
    const poll = async () => {
      try {
        pollCount++;
        
        // 检查是否超过最大轮询次数
        if (pollCount > finalConfig.maxPollTimes) {
          error.value = '轮询超时，请刷新二维码';
          stopPolling();
          return;
        }
        
        const response = await api.get<ScanStatusResponse>(`/status/${qrCodeData.value!.uuid}`);
        scanStatus.value = response.data;
        
        switch (response.data.statusCode) {
          case LoginStatus.WaitingScan:
            // 继续轮询
            pollTimer = setTimeout(poll, finalConfig.pollInterval);
            break;
            
          case LoginStatus.Scanned:
            // 已扫码，显示用户信息，继续轮询等待确认
            if (response.data.userInfo) {
              userInfo.value = response.data.userInfo;
            }
            pollTimer = setTimeout(poll, finalConfig.pollInterval);
            break;
            
          case LoginStatus.Confirmed:
            // 登录成功
            if (response.data.userInfo) {
              userInfo.value = response.data.userInfo;
            }
            if (response.data.accessToken) {
              accessToken.value = response.data.accessToken;
            }
            stopPolling();
            break;
            
          case LoginStatus.Expired:
            // 二维码过期
            error.value = response.data.message || '二维码已过期';
            stopPolling();
            break;
            
          default:
            error.value = response.data.message || '未知状态';
            stopPolling();
            break;
        }
      } catch (err: any) {
        console.error('轮询扫码状态失败:', err);
        // 网络错误时继续轮询，避免因临时网络问题中断
        if (pollCount <= finalConfig.maxPollTimes) {
          pollTimer = setTimeout(poll, finalConfig.pollInterval);
        } else {
          error.value = '网络连接失败';
          stopPolling();
        }
      }
    };
    
    // 立即执行第一次轮询
    poll();
  };

  /**
   * 停止轮询
   */
  const stopPolling = () => {
    if (pollTimer) {
      clearTimeout(pollTimer);
      pollTimer = null;
    }
  };

  /**
   * 刷新二维码
   */
  const refreshQRCode = async (): Promise<boolean> => {
    stopPolling();
    resetState();
    return await generateQRCode();
  };

  /**
   * 重置状态
   */
  const resetState = () => {
    qrCodeData.value = null;
    scanStatus.value = null;
    userInfo.value = null;
    accessToken.value = null;
    error.value = null;
    pollCount = 0;
  };

  /**
   * 验证Token
   */
  const verifyToken = async (token: string): Promise<boolean> => {
    try {
      const response = await api.post('/verify', { token });
      return response.data.valid === true;
    } catch (err) {
      console.error('验证Token失败:', err);
      return false;
    }
  };

  /**
   * 登出
   */
  const logout = () => {
    stopPolling();
    resetState();
    // 清除本地存储的token
    localStorage.removeItem('wechat_access_token');
    localStorage.removeItem('wechat_user_info');
  };

  /**
   * 保存登录状态到本地存储
   */
  const saveLoginState = () => {
    if (accessToken.value) {
      localStorage.setItem('wechat_access_token', accessToken.value);
    }
    if (userInfo.value) {
      localStorage.setItem('wechat_user_info', JSON.stringify(userInfo.value));
    }
  };

  /**
   * 从本地存储恢复登录状态
   */
  const restoreLoginState = async (): Promise<boolean> => {
    const token = localStorage.getItem('wechat_access_token');
    const userInfoStr = localStorage.getItem('wechat_user_info');
    
    if (token && userInfoStr) {
      // 验证token是否仍然有效
      const isValid = await verifyToken(token);
      if (isValid) {
        accessToken.value = token;
        userInfo.value = JSON.parse(userInfoStr);
        return true;
      } else {
        // Token无效，清除本地存储
        localStorage.removeItem('wechat_access_token');
        localStorage.removeItem('wechat_user_info');
      }
    }
    
    return false;
  };

  // 计算属性
  const isLoggedIn = ref(false);
  const isScanned = ref(false);
  const isExpired = ref(false);
  const isWaitingScan = ref(false);

  // 监听状态变化
  const updateComputedStates = () => {
    isLoggedIn.value = !!(accessToken.value && userInfo.value);
    isScanned.value = scanStatus.value?.statusCode === LoginStatus.Scanned;
    isExpired.value = scanStatus.value?.statusCode === LoginStatus.Expired;
    isWaitingScan.value = scanStatus.value?.statusCode === LoginStatus.WaitingScan;
    
    // 登录成功时保存状态
    if (isLoggedIn.value) {
      saveLoginState();
    }
  };

  // 清理定时器
  onUnmounted(() => {
    stopPolling();
  });

  return {
    // 状态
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
    
    // 方法
    generateQRCode,
    refreshQRCode,
    startPolling,
    stopPolling,
    resetState,
    verifyToken,
    logout,
    restoreLoginState,
    updateComputedStates
  };
}