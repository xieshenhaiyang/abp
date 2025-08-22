<template>
  <div id="app">
    <WeChatLogin
      :api-base-url="apiBaseUrl"
      :auto-start="true"
      @login-success="handleLoginSuccess"
      @login-error="handleLoginError"
      @logout="handleLogout"
    />
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import WeChatLogin from '@/components/WeChatLogin.vue';
import type { WeChatUserInfo } from '@/types/wechat';

// API配置
const apiBaseUrl = ref('https://localhost:7001/api/WeChatLogin');

// 处理登录成功
const handleLoginSuccess = (userInfo: WeChatUserInfo, accessToken: string) => {
  console.log('登录成功:', userInfo);
  console.log('访问令牌:', accessToken);
  
  // 这里可以进行登录后的处理，比如：
  // 1. 保存用户信息到全局状态
  // 2. 跳转到主页面
  // 3. 发送登录成功的通知
  
  // 示例：显示欢迎消息
  alert(`欢迎您，${userInfo.nickName}！`);
};

// 处理登录错误
const handleLoginError = (error: string) => {
  console.error('登录错误:', error);
  
  // 这里可以进行错误处理，比如：
  // 1. 显示错误提示
  // 2. 记录错误日志
  // 3. 提供重试选项
};

// 处理登出
const handleLogout = () => {
  console.log('用户已登出');
  
  // 这里可以进行登出后的处理，比如：
  // 1. 清除全局状态
  // 2. 跳转到登录页面
  // 3. 清除本地存储的用户数据
};
</script>

<style>
#app {
  font-family: Avenir, Helvetica, Arial, sans-serif;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}

* {
  margin: 0;
  padding: 0;
  box-sizing: border-box;
}

body {
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', 'Roboto', 'Oxygen',
    'Ubuntu', 'Cantarell', 'Fira Sans', 'Droid Sans', 'Helvetica Neue',
    sans-serif;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}
</style>