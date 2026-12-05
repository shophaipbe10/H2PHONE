import { Checkbox, Form, Tooltip } from 'antd'
import { InfoCircleOutlined, QuestionCircleOutlined } from '@ant-design/icons'
import type { ReactNode } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { AdbNodeType } from '@/types/workFlow.type'
import { ADB_NODE_OPTIONS } from '../../constants'

export const clickByOptions = [
  { label: 'Text', value: 'text' },
  { label: 'Text Contains', value: 'textContains' },
  { label: 'Resource ID', value: 'resourceId' },
  { label: 'Resource ID Contains', value: 'resourceIdContains' },
  { label: 'Content Description', value: 'contentDesc' },
  { label: 'Content Description Contains', value: 'contentDescContains' },
  { label: 'XPath', value: 'xpath' },
  { label: 'Class', value: 'class' },
]

const selectorHelp: Record<string, { description: string; example: string; matches: string }> = {
  text: {
    description: 'Khớp chính xác toàn bộ nội dung text của phần tử.',
    example: 'Đăng nhập',
    matches: 'Chỉ khớp phần tử có text đúng bằng “Đăng nhập”.',
  },
  textContains: {
    description: 'Khớp phần tử có text chứa từ hoặc đoạn đã nhập.',
    example: 'ID:',
    matches: 'Ví dụ text tìm thấy: ID: 123456',
  },
  resourceId: {
    description: 'Khớp chính xác resource-id được khai báo trong ứng dụng Android.',
    example: 'com.example.app:id/login_button',
    matches: 'Dùng ID lấy từ Appium Inspector hoặc uiautomator dump.',
  },
  resourceIdContains: {
    description: 'Khớp phần ổn định của resource-id, phù hợp khi package của app clone thay đổi.',
    example: ':id/btn... hoặc btn...',
    matches: 'Ví dụ khớp com.example.clone123:id/btnLoginOrRegister1 mà không phụ thuộc tên package.',
  },
  contentDesc: {
    description: 'Khớp chính xác nội dung mô tả trợ năng content-desc.',
    example: 'Nút đăng nhập',
    matches: 'Phù hợp với phần tử có content-desc đúng bằng “Nút đăng nhập”.',
  },
  contentDescContains: {
    description: 'Khớp phần tử có content-desc chứa đoạn đã nhập.',
    example: 'đăng nhập',
    matches: 'Khớp content-desc như “Nút đăng nhập tài khoản”.',
  },
  xpath: {
    description: 'Tìm phần tử bằng biểu thức XPath từ cây giao diện Android.',
    example: "//*[@class='android.widget.Button' and @text='Đăng nhập']",
    matches: 'Dùng khi cần kết hợp nhiều thuộc tính để xác định chính xác phần tử.',
  },
  class: {
    description: 'Khớp chính xác tên class Android của phần tử.',
    example: 'android.widget.Button',
    matches: 'Nếu có nhiều phần tử cùng class, hệ thống sử dụng phần tử khớp đầu tiên.',
  },
}

export function SelectorHelp({ by }: { by?: string }) {
  const help = by ? selectorHelp[by] : undefined
  if (!help) return null

  return (
    <div className="rounded-xl border border-[var(--border-default)] bg-blue-50 p-3 text-xs leading-5 text-[var(--text-secondary)]">
      <div className="font-semibold text-[var(--text-primary)]">{help.description}</div>
      <div className="mt-2">
        <span className="font-semibold">Giá trị ví dụ:</span>{' '}
        <code className="break-all rounded bg-white px-1.5 py-0.5 text-blue-700">{help.example}</code>
      </div>
      <div className="mt-1 text-[var(--text-tertiary)]">{help.matches}</div>
    </div>
  )
}

export const apiMethodOptions = [
  { label: 'GET', value: 'GET' },
  { label: 'POST', value: 'POST' },
  { label: 'PUT', value: 'PUT' },
  { label: 'PATCH', value: 'PATCH' },
  { label: 'DELETE', value: 'DELETE' },
]

export const randomTextModeOptions = [
  { label: 'Ngẫu nhiên', value: 'randomAll' },
  { label: 'Họ + tên đệm + tên', value: 'fullName' },
  { label: 'Họ tên + năm sinh', value: 'fullNameYear' },
  { label: 'Họ tên + số ngẫu nhiên', value: 'fullNameNumber' },
  { label: 'Tên + họ', value: 'firstLast' },
  { label: 'Tên + họ + năm sinh', value: 'firstLastYear' },
  { label: 'Tên + họ + số ngẫu nhiên', value: 'firstLastNumber' },
  { label: 'Tên + tên đệm', value: 'firstMiddle' },
  { label: 'Tên + tên đệm + năm sinh', value: 'firstMiddleYear' },
  { label: 'Tên + tên đệm + số ngẫu nhiên', value: 'firstMiddleNumber' },
  { label: 'Họ + tên', value: 'lastFirst' },
  { label: 'Họ + tên + năm sinh', value: 'lastFirstYear' },
  { label: 'Họ + tên + số ngẫu nhiên', value: 'lastFirstNumber' },
  { label: 'Tên đệm + tên', value: 'middleFirst' },
  { label: 'Tên đệm + tên + năm sinh', value: 'middleFirstYear' },
  { label: 'Tên đệm + tên + số ngẫu nhiên', value: 'middleFirstNumber' },
  { label: 'Tên + năm sinh', value: 'nameYear' },
  { label: 'Tên + số ngẫu nhiên', value: 'nameNumber' },
]

export const triggerNodeTypeOptions = ADB_NODE_OPTIONS.filter((item) => item.type !== 'workflow_cycle' && item.type !== 'end').map(
  (item) => ({
    label: `${item.label} (${item.type})`,
    value: item.type,
  }),
)

export const buildExtractionRegex = (sampleInput?: string, sampleOutput?: string) => {
  if (!sampleInput || !sampleOutput) return ''
  const outputIndex = sampleInput.indexOf(sampleOutput)
  if (outputIndex < 0) return ''
  const escapeRegex = (value: string) => value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  const prefix = escapeRegex(sampleInput.slice(0, outputIndex))
  const suffix = escapeRegex(sampleInput.slice(outputIndex + sampleOutput.length))
  const capture = /^\d+$/.test(sampleOutput) ? '(\\d+)' : suffix ? '(.+?)' : '(.+)'
  return `${prefix}${capture}${suffix}`
}

export function DelayField() {
  return <FloatingField name="delaySeconds" label="Độ trễ trước khi chạy (giây)" type="number" style={STYLES.DEFAULT} />
}

export function NodeBehaviorOptions({
  nodeType,
  children,
  workflowOptions = [],
}: {
  nodeType: AdbNodeType
  children?: ReactNode
  workflowOptions?: { label: string; value: string }[]
}) {
  const canCompleteCycle = nodeType !== 'start' && nodeType !== 'end' && nodeType !== 'workflow_cycle'
  const form = Form.useFormInstance()
  const checkInternetAndReboot = Form.useWatch(['connectWifi', 'checkInternetAndReboot'], form)
  const getVariableType = Form.useWatch(['getVariable', 'variableType'], form)
  const proxyAction = Form.useWatch(['proxy', 'action'], form)
  const checkDuplicateProxy = Form.useWatch(['proxy', 'checkDuplicate'], form)
  const autoContinueNextDay = Form.useWatch(['workflowCycle', 'autoContinueNextDay'], form)

  const selectExclusiveErrorBehavior = (
    selected: 'retryUntilSuccess' | 'restartCycleOnError' | 'stopAllLoopsOnError',
    checked: boolean,
  ) => {
    if (!checked) return

    for (const behavior of ['retryUntilSuccess', 'restartCycleOnError', 'stopAllLoopsOnError'] as const) {
      if (behavior !== selected) form.setFieldValue(behavior, false)
    }
    form.setFieldValue('runDefaultWorkflowOnError', false)
  }

  return (
    <section className="space-y-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
      {children}

      {nodeType !== 'workflow_cycle' && nodeType !== 'change_phone' && (
        <Form.Item className="!mb-0" name="checkOnlineFromThisNode" valuePropName="checked" initialValue={false}>
          <Checkbox>
            <span className="inline-flex items-center gap-2">
              Kiểm tra online từ node này
              <Tooltip title="Từ node này trở về sau, mỗi node đều kiểm tra thiết bị. Nếu offline, hệ thống gửi Telegram và giữ nguyên node hiện tại để chờ thiết bị kết nối lại. Khi online, hệ thống gửi thông báo và tiếp tục chạy node đó.">
                <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
              </Tooltip>
            </span>
          </Checkbox>
        </Form.Item>
      )}

      {nodeType === 'connect_wifi' && (
        <>
          <Form.Item className="!mb-0" name={['connectWifi', 'checkInternetAndReboot']} valuePropName="checked" initialValue={true}>
            <Checkbox>
              <span className="inline-flex items-center gap-2">
                Lỗi Internet: tự reboot modem
                <Tooltip title="Kiểm tra Android VALIDATED, HTTP khi máy hỗ trợ curl và ping. Lỗi đủ số lượt liên tiếp sẽ reboot modem; một lượt thành công sẽ xoá bộ đếm.">
                  <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                </Tooltip>
              </span>
            </Checkbox>
          </Form.Item>

          {checkInternetAndReboot && (
            <FloatingField
              name={['connectWifi', 'rebootAfterConsecutiveFailures']}
              label="Lỗi liên tiếp để reboot"
              type="number"
              required
              rules={[
                { required: true, message: 'Vui lòng nhập số lượt lỗi' },
                { type: 'number', min: 1, max: 20, message: 'Số lượt lỗi phải từ 1 đến 20' },
              ]}
              style={STYLES.DEFAULT}
            />
          )}
        </>
      )}

      {nodeType === 'workflow_cycle' && (
        <div className="space-y-3">
          <Form.Item className="!mb-0" name={['workflowCycle', 'autoContinueNextDay']} valuePropName="checked" initialValue={false}>
            <Checkbox>
              <span className="inline-flex items-center gap-2">
                Chạy tiếp sang ngày mới
                <Tooltip title="Khi hoàn thành toàn bộ target trong ngày, thiết bị giữ trạng thái chờ và tự chạy lại sau 00:00. Khi sang ngày mới, tiến độ Reg và No Reg đều được tính lại từ đầu, kể cả ngày trước chưa đủ target. Bỏ chọn để kết thúc workflow như bình thường.">
                  <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                </Tooltip>
              </span>
            </Checkbox>
          </Form.Item>
          {autoContinueNextDay && (
            <div className="rounded-xl border border-blue-100 bg-blue-50/60 p-3">
              <FloatingField
                name={['workflowCycle', 'waitingWorkflowId']}
                label="Workflow chạy tiếp"
                type="select"
                options={workflowOptions}
                required
                style={STYLES.DEFAULT}
              />
            </div>
          )}
        </div>
      )}

      {canCompleteCycle && (
        <>
          <Form.Item className="!mb-0" name="isCycleCompletionNode" valuePropName="checked" initialValue={false}>
            <Checkbox>
              <span className="inline-flex items-center gap-2">
                Chốt lượt
                <Tooltip title="Chọn tối đa một bước để chốt lượt. Nếu không chọn, hệ thống dùng bước Kết thúc của luồng chính; không dùng bước của luồng phụ.">
                  <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                </Tooltip>
              </span>
            </Checkbox>
          </Form.Item>
          <Form.Item className="!mb-0" name="incrementAccountActivity" valuePropName="checked" initialValue={false}>
            <Checkbox>
              <span className="inline-flex items-center gap-2">
                Tăng hoạt động
                <Tooltip title="Khi bước chạy thành công, tăng số hoạt động của tài khoản {{account}}. Với CAPTCHA âm thanh, chỉ tăng khi nhận được văn bản.">
                  <InfoCircleOutlined className="text-[var(--theme-primary)]" onClick={(event) => event.stopPropagation()} />
                </Tooltip>
              </span>
            </Checkbox>
          </Form.Item>
          <Form.Item className="!mb-0" name="isChildWorkflowTriggerNode" valuePropName="checked" initialValue={false}>
            <Checkbox>
              <span className="inline-flex items-center gap-2">
                Mốc chạy luồng con
                <Tooltip title="Chọn tối đa một bước làm mốc. Khi bước này hoàn thành, luồng cha tạm dừng để chạy luồng con ngay, sau đó mới tiếp tục bước kế tiếp. Nếu không chọn, luồng con chạy sau khi luồng cha kết thúc.">
                  <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                </Tooltip>
              </span>
            </Checkbox>
          </Form.Item>
        </>
      )}

      {nodeType === 'proxy' && proxyAction === 'get_and_set' && (
        <div className="space-y-3">
          <Form.Item className="!mb-0" name={['proxy', 'checkDuplicate']} valuePropName="checked" initialValue={false}>
            <Checkbox>Kiểm tra IP trùng hay không</Checkbox>
          </Form.Item>
          {checkDuplicateProxy && (
            <section className="rounded-xl border border-[#AAD6FF] bg-blue-50/40 p-3">
              <Form.Item
                className="!mb-0"
                name={['proxy', 'duplicateRunTypes']}
                label="Áp dụng trong vòng lặp"
                initialValue={['reg', 'login']}
                rules={[{ type: 'array', min: 1, message: 'Chọn ít nhất một loại lượt' }]}
              >
                <Checkbox.Group
                  className="!flex !flex-nowrap items-center gap-2 [&_.ant-checkbox-wrapper]:!m-0 [&_.ant-checkbox-wrapper]:!whitespace-nowrap"
                  options={[{ label: 'REG', value: 'reg' }, { label: 'NO REG', value: 'no_reg' }, { label: 'LOGIN', value: 'login' }]}
                />
              </Form.Item>
              <p className="mb-0 mt-2 text-xs text-[var(--text-tertiary)]">Ngoài vòng lặp: luôn kiểm tra trùng và lưu IP.</p>
            </section>
          )}
        </div>
      )}

      <Form.Item className="!mb-0" name="notifyTelegramOnError" valuePropName="checked" initialValue={false}>
        <Checkbox>
          <span className="inline-flex items-center gap-2">
            Báo Telegram khi lỗi
            <Tooltip
              title={
                nodeType === 'workflow_cycle'
                  ? 'Báo lỗi khi vòng lặp dừng vì đạt số lỗi liên tiếp đã cấu hình.'
                  : 'Sau khi bước chạy hết một chu kỳ retry mà vẫn lỗi, gửi đúng một thông báo Telegram cho chu kỳ đó.'
              }
            >
              <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
            </Tooltip>
          </span>
        </Checkbox>
      </Form.Item>

      {nodeType !== 'workflow_cycle' && (
        <Form.Item className="!mb-0" name="retryUntilSuccess" valuePropName="checked" initialValue={false}>
          <Checkbox onChange={(event) => selectExclusiveErrorBehavior('retryUntilSuccess', event.target.checked)}>
            <span className="inline-flex items-center gap-2">
              Tự thử lại khi lỗi
              <Tooltip title="Sau khi chạy hết một chu kỳ retry mà vẫn lỗi, chờ 10 giây, đặt lại bộ đếm và bắt đầu chu kỳ retry mới. Lặp tới khi thành công hoặc luồng bị dừng.">
                <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
              </Tooltip>
            </span>
          </Checkbox>
        </Form.Item>
      )}

      {nodeType === 'get_variable' && getVariableType === 'phone' && (
        <Form.Item className="!mb-0" name="runDefaultWorkflowOnError" valuePropName="checked" initialValue={false}>
          <Checkbox
            onChange={(event) => {
              if (!event.target.checked) return
              form.setFieldValue('retryUntilSuccess', false)
              form.setFieldValue('restartCycleOnError', false)
              form.setFieldValue('stopAllLoopsOnError', false)
            }}
          >
            <span className="inline-flex items-center gap-2">
              Lỗi thì chạy flow mặc định
              <Tooltip title="Khi lấy số thất bại sau các lần thử của nhà cung cấp, dừng luồng hiện tại và chạy flow mặc định từ bước đầu tiên trên đúng lượt đang giữ của link đó. Chỉ áp dụng khi lượt đang chạy theo rule tên lượt; nếu REG PHONE đang tắt thì vòng lặp đã dùng flow mặc định.">
                <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
              </Tooltip>
            </span>
          </Checkbox>
        </Form.Item>
      )}

      {canCompleteCycle && (
        <Form.Item className="!mb-0" name="restartCycleOnError" valuePropName="checked" initialValue={false}>
          <Checkbox onChange={(event) => selectExclusiveErrorBehavior('restartCycleOnError', event.target.checked)}>
            <span className="inline-flex items-center gap-2">
              Lỗi thì chạy lượt vòng lặp tiếp theo
              <Tooltip title="Khi bước này lỗi, kết thúc lượt hiện tại và bắt đầu lượt mới của vòng lặp.">
                <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
              </Tooltip>
            </span>
          </Checkbox>
        </Form.Item>
      )}

      {canCompleteCycle && (
        <Form.Item className="!mb-0" name="stopAllLoopsOnError" valuePropName="checked" initialValue={false}>
          <Checkbox onChange={(event) => selectExclusiveErrorBehavior('stopAllLoopsOnError', event.target.checked)}>
            <span className="inline-flex items-center gap-2">
              Lỗi thì dừng toàn bộ vòng lặp
              <Tooltip title="Khi bước này lỗi, dừng toàn bộ luồng vòng lặp, kể cả khi lỗi xảy ra trong flow Lặp ReCaptcha.">
                <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
              </Tooltip>
            </span>
          </Checkbox>
        </Form.Item>
      )}
    </section>
  )
}
