// 微信登录相关类型定义

export interface QRCodeResponse {
  uuid: string;
  qrCodeUrl: string;
  qrCodeBase64: string;
  expireTime: string;
}

export interface ScanStatusResponse {
  statusCode: number;
  message: string;
  userInfo?: WeChatUserInfo;
  accessToken?: string;
}

export interface WeChatUserInfo {
  openId: string;
  unionId: string;
  nickName: string;
  headImgUrl: string;
  sex: number;
  country: string;
  province: string;
  city: string;
}

export enum LoginStatus {
  WaitingScan = 408,  // 等待扫码
  Scanned = 201,      // 已扫码待确认
  Confirmed = 200,    // 已确认登录
  Expired = 400       // 已过期
}

export interface WeChatLoginConfig {
  apiBaseUrl: string;
  pollInterval: number; // 轮询间隔（毫秒）
  maxPollTimes: number; // 最大轮询次数
}

export interface LoginResult {
  success: boolean;
  userInfo?: WeChatUserInfo;
  accessToken?: string;
  message?: string;
}