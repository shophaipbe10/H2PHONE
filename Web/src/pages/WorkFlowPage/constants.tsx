import React from 'react'

import {
  AimOutlined,
  AudioOutlined,
  ApiOutlined,
  AppstoreAddOutlined,
  BorderOutlined,
  CodeOutlined,
  DownloadOutlined,
  EditOutlined,
  GlobalOutlined,
  KeyOutlined,
  MobileOutlined,
  PlayCircleOutlined,
  PoweroffOutlined,
  SearchOutlined,
  FileSearchOutlined,
  SwapOutlined,
  TagsOutlined,
  WifiOutlined,
} from '@ant-design/icons'

import type { AdbNodeConfig, AdbNodeType, GetVariableType } from '../../types/workFlow.type'

export const GET_VARIABLE_OPTIONS: {
  label: string
  value: GetVariableType
  description: string
}[] = [
  {
    label: 'Số điện thoại',
    value: 'phone',
    description: 'Lấy số điện thoại và lưu vào {{account}}',
  },
  {
    label: 'OTP điện thoại',
    value: 'phone_otp',
    description: 'Lấy OTP SMS và lưu vào {{otp}}',
  },
  {
    label: 'Tài khoản Gmail',
    value: 'gmail',
    description: 'Lấy Gmail và lưu vào {{account}}',
  },
  {
    label: 'OTP Gmail',
    value: 'gmail_otp',
    description: 'Lấy OTP Gmail và lưu vào {{otp}}',
  },
]

export const ADB_NODE_OPTIONS: {
  type: AdbNodeType
  label: string
  icon: React.ReactNode
}[] = [
  {
    type: 'start_app',
    label: 'Mở ứng dụng',
    icon: <PlayCircleOutlined />,
  },
  {
    type: 'open_web',
    label: 'Mở link',
    icon: <GlobalOutlined />,
  },
  {
    type: 'install_app',
    label: 'Cài ứng dụng',
    icon: <AppstoreAddOutlined />,
  },
  {
    type: 'check_apk_download',
    label: 'Kiểm tra tải APK',
    icon: <DownloadOutlined />,
  },
  {
    type: 'touch',
    label: 'Chạm tọa độ',
    icon: <AimOutlined />,
  },
  {
    type: 'click_element',
    label: 'Nhấn phần tử',
    icon: <SearchOutlined />,
  },
  {
    type: 'save_data',
    label: 'Lưu dữ liệu',
    icon: <TagsOutlined />,
  },
  {
    type: 'workflow_cycle',
    label: 'Vòng lặp luồng chạy',
    icon: <SwapOutlined />,
  },
  {
    type: 'join_flow',
    label: 'Nối Flow',
    icon: <SwapOutlined />,
  },
  {
    type: 'repeat_recaptcha',
    label: 'Lặp ReCatpcha',
    icon: <SwapOutlined />,
  },
  {
    type: 'extract_element',
    label: 'Lấy dữ liệu phần tử',
    icon: <FileSearchOutlined />,
  },
  {
    type: 'check_invite_code',
    label: 'Kiểm tra CODE',
    icon: <SearchOutlined />,
  },
  {
    type: 'type_text',
    label: 'Nhập văn bản',
    icon: <EditOutlined />,
  },
  {
    type: 'swipe',
    label: 'Vuốt màn hình',
    icon: <SwapOutlined />,
  },
  {
    type: 'press_key',
    label: 'Bấm phím',
    icon: <BorderOutlined />,
  },
  {
    type: 'shell',
    label: 'Chạy lệnh Shell',
    icon: <CodeOutlined />,
  },
  {
    type: 'change_phone',
    label: 'Đổi thông tin máy',
    icon: <MobileOutlined />,
  },
  {
    type: 'get_variable',
    label: 'Lấy biến nhà cung cấp',
    icon: <DownloadOutlined />,
  },
  {
    type: 'proxy',
    label: 'Proxy',
    icon: <WifiOutlined />,
  },
  {
    type: 'connect_wifi',
    label: 'Kết nối Wi-Fi',
    icon: <WifiOutlined />,
  },
  {
    type: 'api_request',
    label: 'Gọi API custom',
    icon: <ApiOutlined />,
  },
  {
    type: 'set_variable',
    label: 'Gán biến',
    icon: <TagsOutlined />,
  },
  {
    type: 'random_text',
    label: 'Tạo văn bản ngẫu nhiên',
    icon: <KeyOutlined />,
  },
  {
    type: 'captcha',
    label: 'CAPTCHA âm thanh',
    icon: <AudioOutlined />,
  },
  {
    type: 'end',
    label: 'Kết thúc',
    icon: <PoweroffOutlined />,
  },
]

export const getNodeLabel = (type: AdbNodeType, config?: AdbNodeConfig) => {
  if (type === 'start') return 'Bắt đầu'
  if (type === 'end') return 'Kết thúc'
  if (type === 'proxy') return 'Proxy'

  if (type === 'get_variable') {
    const variableType = config?.getVariable?.variableType

    if (variableType === 'phone' || variableType === 'phone_otp') return 'Điện thoại'
    if (variableType === 'gmail' || variableType === 'gmail_otp') return 'Gmail'
  }

  return ADB_NODE_OPTIONS.find((item) => item.type === type)?.label || type
}

export const DEFAULT_NODE_CONFIG: Record<AdbNodeType, any> = {
  start: {},
  end: {},

  start_app: {
    delaySeconds: 1,
    packageName: '',
    activityName: '',
  },

  open_web: {
    delaySeconds: 1,
    openWeb: {
      url: '',
    },
  },

  install_app: {
    delaySeconds: 1,
    installApp: {
      apkPath: '',
    },
  },
  check_apk_download: {
    delaySeconds: 0,
    checkApkDownload: { fileName: '' },
  },

  touch: {
    delaySeconds: 1,
    x: 500,
    y: 800,
  },

  click_element: {
    delaySeconds: 1,
    by: 'text',
    value: '',
    timeoutSeconds: 5,
    autoScroll: false,
    maxScrollAttempts: 5,
  },

  save_data: {
    delaySeconds: 0,
    saveData: { variableName: 'data' },
  },

  workflow_cycle: {
    delaySeconds: 0,
    workflowCycle: {
      mode: 'random',
      maxConsecutiveErrors: 3,
      autoRestartAfterErrors: false,
      errorRestartDelayMinutes: 0,
      delayBetweenCyclesSeconds: 0,
      codeConfigId: '',
      telegramProgressInterval: 0,
      autoContinueNextDay: false,
      waitingWorkflowId: '',
      enableChildWorkflowTrigger: false,
      scheduleConfigId: '',
      defaultRunType: 'reg',
      defaultWorkflowId: '',
      defaultChildWorkflowId: '',
      rules: [],
      triggerRule: { scheduleGroupId: '' },
      links: [],
    },
  },

  repeat_recaptcha: {
    delaySeconds: 0,
    repeatRecaptcha: {
      workflowId: '',
      maxAttempts: 3,
      stopBy: 'variableNotEmpty',
      stopValue: 'captchaText',
      delayBetweenAttemptsSeconds: 1,
      pressBackBeforeRetry: false,
    },
  },

  join_flow: {
    delaySeconds: 0,
    joinFlow: { workflowIds: [''] },
  },

  extract_element: {
    delaySeconds: 1,
    by: 'textContains',
    value: '',
    sampleInput: '',
    sampleOutput: '',
    regex: '',
    saveAs: '',
    fallbackValue: '',
    timeoutSeconds: 5,
  },

  check_invite_code: {
    delaySeconds: 1,
    by: 'text',
    value: '',
    expectedCode: '',
    timeoutSeconds: 5,
    scrollAttempts: 1,
  },

  type_text: {
    delaySeconds: 1,
    text: '',
  },

  swipe: {
    delaySeconds: 1,
    x1: 500,
    y1: 1200,
    x2: 500,
    y2: 300,
    duration: 400,
  },

  press_key: {
    delaySeconds: 1,
    keyCode: 4,
  },

  shell: {
    delaySeconds: 1,
    command: '',
  },

  change_phone: {
    delaySeconds: 1,
    changePhone: {},
  },

  get_variable: {
    delaySeconds: 1,
    getVariable: {
      variableType: 'phone',
    },
  },

  proxy: {
    delaySeconds: 1,
    proxy: { action: 'get', value: '', checkDuplicate: false, duplicateRunTypes: ['reg'] },
  },

  connect_wifi: {
    delaySeconds: 1,
    connectWifi: {
      ssid: '',
      password: '',
      checkInternetAndReboot: true,
      rebootAfterConsecutiveFailures: 2,
    },
  },

  api_request: {
    delaySeconds: 1,
    api: {
      method: 'GET',
      url: '',
      headers: [],
      body: '',
      saveAs: '',
      responsePath: '',
    },
  },

  set_variable: {
    delaySeconds: 1,
    variable: {
      variableName: '',
      value: '',
    },
  },

  random_text: {
    delaySeconds: 1,
    randomText: {
      variableName: 'password',
      mode: 'randomAll',
      minYear: 1990,
      maxYear: 2005,
      numberLength: 4,
    },
  },

  captcha: {
    delaySeconds: 0,
    captcha: {
      variableName: 'captchaText',
      timeLimitSeconds: 10,
      playAudioOnComputer: false,
    },
  },
}
