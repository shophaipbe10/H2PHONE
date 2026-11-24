export type AdbNodeType =
  | 'start'
  | 'end'
  | 'start_app'
  | 'open_web'
  | 'save_data'
  | 'workflow_cycle'
  | 'join_flow'
  | 'repeat_recaptcha'
  | 'install_app'
  | 'check_apk_download'
  | 'touch'
  | 'click_element'
  | 'extract_element'
  | 'check_invite_code'
  | 'type_text'
  | 'swipe'
  | 'press_key'
  | 'shell'
  | 'change_phone'
  | 'api_request'
  | 'set_variable'
  | 'get_variable'
  | 'proxy'
  | 'connect_wifi'
  | 'random_text'
  | 'captcha'

export type ApiMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'

export type ApiRequestHeader = {
  key: string
  value: string
}

export type ApiRequestConfig = {
  method?: ApiMethod
  url?: string
  headers?: ApiRequestHeader[]
  body?: string
  saveAs?: string
  responsePath?: string
}

export type ChangePhoneConfig = {
  resetFactory?: boolean
  setMediaVolumeAfterChange?: boolean

  countryCode?: string
  countryName?: string
  carrierValue?: string
  carrierName?: string
  carrierMnc?: string
  fixedSimCode?: string

  isAutoRandom?: boolean
  isFakeSim?: boolean
  selectPassSafetyNetDevice?: boolean
  isFakeDeviceMacAddress?: boolean
  isFakeWifiMacAddress?: boolean
  isRemoveGGAccountOnChanger?: boolean
  isNotWipeGGAccountOnChanger?: boolean
  isUnInstallOnChanger?: boolean
  isRandomCarrier?: boolean
  isChangeTimeZone?: boolean
  isFakeLocation?: boolean
  isUseManualWifiName?: boolean
  wifiName?: string
}

export type SetVariableConfig = {
  variableName?: string
  value?: string
}

export type GetVariableType = 'phone' | 'phone_otp' | 'gmail' | 'gmail_otp'

export type GetVariableConfig = {
  variableType?: GetVariableType
}

export type RandomTextMode =
  | 'randomAll'
  | 'fullName'
  | 'fullNameYear'
  | 'fullNameNumber'
  | 'firstLast'
  | 'firstLastYear'
  | 'firstLastNumber'
  | 'firstMiddle'
  | 'firstMiddleYear'
  | 'firstMiddleNumber'
  | 'lastFirst'
  | 'lastFirstYear'
  | 'lastFirstNumber'
  | 'middleFirst'
  | 'middleFirstYear'
  | 'middleFirstNumber'
  | 'nameYear'
  | 'nameNumber'

export type RandomTextConfig = {
  variableName?: string
  mode?: RandomTextMode
  minYear?: number
  maxYear?: number
  numberLength?: number
}

export type CaptchaConfig = {
  variableName?: string
  timeLimitSeconds?: number
  playAudioOnComputer?: boolean
}

export type RepeatRecaptchaConfig = {
  workflowId?: string
  maxAttempts?: number
  stopBy?: AdbNodeConfig['by'] | 'variableNotEmpty'
  stopValue?: string
  delayBetweenAttemptsSeconds?: number
  pressBackBeforeRetry?: boolean
  retryClickBy?: AdbNodeConfig['by']
  retryClickValue?: string
}

export type JoinFlowConfig = {
  workflowIds?: string[]
}

export type ProxyNodeConfig = {
  action?: 'get' | 'set' | 'get_and_set'
  value?: string
  checkDuplicate?: boolean
  duplicateRunTypes?: Array<'reg' | 'no_reg' | 'login'>
}

export type ConnectWifiConfig = {
  ssid?: string
  password?: string
  checkInternetAndReboot?: boolean
  rebootAfterConsecutiveFailures?: number
}

export type OpenWebConfig = {
  url?: string
}

export type QuotaLinkItem = {
  url?: string
  target?: number
  minTarget?: number
  maxTarget?: number
}
export type SaveDataConfig = { variableName?: string }
export type WorkflowCycleRule = {
  enabled?: boolean
  scheduleGroupId?: string
  positions?: string
  runType?: 'reg' | 'no_reg' | 'login'
  loginAccountType?: 'gmail' | 'phone'
  codeConfigId?: string
  codeValue?: string
  workflowId?: string
  childWorkflowId?: string
  triggerNodeType?: AdbNodeType
}
export type WorkflowCycleLink = QuotaLinkItem & {
  scheduleId?: string
  cycleLength?: number
  enableChildWorkflowTrigger?: boolean
  defaultWorkflowId?: string
  defaultChildWorkflowId?: string
  rules?: WorkflowCycleRule[]
  triggerRule?: WorkflowCycleRule
}
export type WorkflowCycleConfig = {
  mode?: 'random' | 'sequential'
  maxConsecutiveErrors?: number
  autoRestartAfterErrors?: boolean
  errorRestartDelayMinutes?: number
  delayBetweenCyclesSeconds?: number
  codeConfigId?: string
  telegramProgressInterval?: number
  autoContinueNextDay?: boolean
  waitingWorkflowId?: string
  enableChildWorkflowTrigger?: boolean
  scheduleConfigId?: string
  defaultRunType?: 'reg' | 'no_reg' | 'login'
  loginAccountType?: 'gmail' | 'phone'
  defaultWorkflowId?: string
  defaultChildWorkflowId?: string
  rules?: WorkflowCycleRule[]
  triggerRule?: WorkflowCycleRule
  links?: WorkflowCycleLink[]
}

export type InstallAppConfig = {
  apkPath?: string
}

export type CheckApkDownloadConfig = {
  fileName?: string
}

export type AdbNodeConfig = {
  /** Node cụ thể dùng để xác nhận hoàn thành một lượt workflow con. */
  isCycleCompletionNode?: boolean
  incrementAccountActivity?: boolean

  /** Node cụ thể làm mốc chạy workflow con ngay sau khi node hoàn thành. */
  isChildWorkflowTriggerNode?: boolean

  /** Gửi thông báo Telegram khi node chạy lỗi. */
  notifyTelegramOnError?: boolean

  /** Giữ workflow tại node và thử lại cho tới khi thành công. */
  retryUntilSuccess?: boolean

  /** Khi node lỗi, kết thúc lượt hiện tại để workflow_cycle chạy lượt mới. */
  restartCycleOnError?: boolean

  /** Khi node lỗi, dừng toàn bộ vòng lặp; độc lập với restartCycleOnError. */
  stopAllLoopsOnError?: boolean

  /** Khi lấy số lỗi, chạy lại lượt từ đầu bằng flow mặc định. */
  runDefaultWorkflowOnError?: boolean

  /** Từ node này trở đi, giữ nguyên node và chờ thiết bị online lại nếu thiết bị offline. */
  checkOnlineFromThisNode?: boolean

  /** Delay trước khi chạy node, đơn vị giây. */
  delaySeconds?: number

  /** Start App */
  packageName?: string
  activityName?: string

  /** Open Web */
  openWeb?: OpenWebConfig
  saveData?: SaveDataConfig
  workflowCycle?: WorkflowCycleConfig
  joinFlow?: JoinFlowConfig
  repeatRecaptcha?: RepeatRecaptchaConfig

  /** Install App */
  installApp?: InstallAppConfig
  checkApkDownload?: CheckApkDownloadConfig

  /** Touch */
  x?: number
  y?: number

  /** Click Element */
  by?: 'text' | 'textContains' | 'resourceId' | 'resourceIdContains' | 'contentDesc' | 'contentDescContains' | 'xpath' | 'class'
  value?: string
  timeoutSeconds?: number
  autoScroll?: boolean
  maxScrollAttempts?: number
  scrollAttempts?: number

  /** Extract Element Text */
  sampleInput?: string
  sampleOutput?: string
  regex?: string
  saveAs?: string
  fallbackValue?: string
  expectedCode?: string

  /** Swipe */
  x1?: number
  y1?: number
  x2?: number
  y2?: number
  duration?: number

  /** Type Text */
  text?: string

  /** Press Key */
  keyCode?: number

  /** Shell */
  command?: string

  /** Change Phone */
  changePhone?: ChangePhoneConfig

  /** API */
  api?: ApiRequestConfig

  /** Set Variable */
  variable?: SetVariableConfig

  /** Get Variable */
  getVariable?: GetVariableConfig

  proxy?: ProxyNodeConfig
  connectWifi?: ConnectWifiConfig

  /** Random Text */
  randomText?: RandomTextConfig

  /** Audio CAPTCHA */
  captcha?: CaptchaConfig
}

export type WorkflowNodeRunStatus = 'pending' | 'running' | 'success' | 'failed'

export type WorkflowNodeRuntimeState = {
  status: WorkflowNodeRunStatus
  message?: string
  startedAt?: string
  endedAt?: string
  durationMs?: number
  output?: unknown
}

/**
 * Dữ liệu chỉ dùng ở React Flow phía FE.
 * label được suy ra từ type, không gửi xuống BE.
 */
export type AdbFlowNodeData = {
  label: string
  type: AdbNodeType
  actionText?: string
  config?: AdbNodeConfig
  runtime?: WorkflowNodeRuntimeState
}

/**
 * Payload node lưu xuống BE.
 * Không lưu label vì label là cố định theo type.
 */
export type AdbWorkflowNode = {
  id: string
  type: AdbNodeType
  actionText: string
  position: {
    x: number
    y: number
  }
  config?: AdbNodeConfig
}

export type AdbWorkflowEdge = {
  id: string
  source: string
  sourceHandle?: string | null
  target: string
}

export type AdbWorkflowPayload = {
  deviceId?: string
  nodes: AdbWorkflowNode[]
  edges: AdbWorkflowEdge[]
}

export type RunDeviceWorkflowPayload = {
  deviceIds: string[]
  workflowId?: string

  /** Chạy workflow chưa lưu. */
  nodes?: AdbWorkflowNode[]
  edges?: AdbWorkflowEdge[]

  /** Giữ lại để tương thích API dạng bọc workflow. */
  workflow?: AdbWorkflowPayload

  runMode?: 'sequential' | 'parallel'
}

export type WorkflowVariableContext = Record<string, unknown>

export type WorkflowRunLog = {
  deviceId: string
  sequence: number
  nodeId: string
  nodeType: AdbNodeType
  actionText: string
  status: WorkflowNodeRunStatus
  message?: string
  startedAt?: string
  endedAt?: string
  durationMs?: number
  output?: unknown
}

export type WorkflowLogStatus = 'running' | 'success' | 'failed' | 'stopped'

export type WorkflowLogItem = {
  id: string
  runId: string
  workflowId?: string | null
  workflowName?: string | null
  deviceId: string
  nodeId?: string | null
  nodeType?: string | null
  actionText: string
  status: WorkflowLogStatus
  message: string
  errorMessage?: string | null
  createdAt: string
}

export type RunningWorkflowInfo = {
  deviceId: string
  currentCode?: string | null
  workflowId?: string | null
  workflowName?: string | null
  loginDate?: string | null
  isNamedCycleRuleActive: boolean
  waitingWorkflowName?: string | null
  isStopRequested: boolean
}

export type WorkflowFileItem = {
  id: string
  name: string
  folderId?: string
  sortOrder?: number
  nodes: AdbWorkflowNode[]
  edges: AdbWorkflowEdge[]
  createdAt?: string
  updatedAt?: string
}

export type SaveWorkflowPayload = {
  id?: string
  name: string
  folderId?: string
  nodes: AdbWorkflowNode[]
  edges: AdbWorkflowEdge[]
}

export type WorkflowFolderItem = {
  id: string
  name: string
  sortOrder: number
}

export type RunWorkflowPayload = {
  deviceIds: string[]
  loginDate?: string
  workflowId?: string
  nodes?: AdbWorkflowNode[]
  edges?: AdbWorkflowEdge[]
  runMode?: 'sequential' | 'parallel'
}

export type WorkflowRunResult = {
  message: string
  stopped?: boolean
  total: number
  results: Array<{
    deviceId: string
    success: boolean
    message: string
    variables?: Record<string, any>
    logs?: any[]
  }>
}

export type SaveWorkflowResponse = {
  message: string
  data: WorkflowFileItem
}
