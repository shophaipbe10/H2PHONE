import { Checkbox, Form, Tooltip } from 'antd'
import { QuestionCircleOutlined } from '@ant-design/icons'
import { useEffect, useRef } from 'react'
import type { Node } from '@xyflow/react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import type { AdbFlowNodeData, AdbNodeConfig } from '../../../../types/workFlow.type'
import ChangePhoneConfig from './ChangePhoneConfig'
import { ADB_NODE_OPTIONS, GET_VARIABLE_OPTIONS } from '../../constants'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'

type WorkflowNode = Node<AdbFlowNodeData, 'adbNode'>

type NodeConfigFormValues = AdbNodeConfig & {
  actionText?: string
}

type Props = {
  selectedNode?: WorkflowNode | null
  onChangeNode: (
    nodeId: string,
    values: {
      actionText?: string
      config?: AdbNodeConfig
    },
  ) => void
  onDeleteNode: (nodeId: string) => void
  workflowOptions: { label: string; value: string }[]
}

const clickByOptions = [
  { label: 'Text', value: 'text' },
  { label: 'Text Contains', value: 'textContains' },
  { label: 'Resource ID', value: 'resourceId' },
  { label: 'Content Desc', value: 'contentDesc' },
  {
    label: 'Content Desc Contains',
    value: 'contentDescContains',
  },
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

function SelectorHelp({ by }: { by?: string }) {
  const help = by ? selectorHelp[by] : undefined
  if (!help) return null

  return (
    <div className="rounded-xl border border-[var(--border-default)] bg-blue-50 p-3 text-xs leading-5 text-[var(--text-secondary)]">
      <div className="font-semibold text-[var(--text-primary)]">{help.description}</div>
      <div className="mt-2">
        <span className="font-semibold">Ví dụ Value:</span>{' '}
        <code className="break-all rounded bg-white px-1.5 py-0.5 text-blue-700">{help.example}</code>
      </div>
      <div className="mt-1 text-[var(--text-tertiary)]">{help.matches}</div>
    </div>
  )
}

const apiMethodOptions = [
  { label: 'GET', value: 'GET' },
  { label: 'POST', value: 'POST' },
  { label: 'PUT', value: 'PUT' },
  { label: 'PATCH', value: 'PATCH' },
  { label: 'DELETE', value: 'DELETE' },
]

const randomTextModeOptions = [
  {
    label: 'Họ tên + năm sinh',
    value: 'fullNameYear',
  },
  {
    label: 'Họ tên + số random',
    value: 'fullNameNumber',
  },
  {
    label: 'Tên + số random',
    value: 'nameNumber',
  },
]

const triggerNodeTypeOptions = ADB_NODE_OPTIONS.filter((item) => item.type !== 'workflow_cycle' && item.type !== 'end').map((item) => ({
  label: `${item.label} (${item.type})`,
  value: item.type,
}))

const buildExtractionRegex = (sampleInput?: string, sampleOutput?: string) => {
  if (!sampleInput || !sampleOutput) return ''
  const outputIndex = sampleInput.indexOf(sampleOutput)
  if (outputIndex < 0) return ''
  const escapeRegex = (value: string) => value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  const prefix = escapeRegex(sampleInput.slice(0, outputIndex))
  const suffix = escapeRegex(sampleInput.slice(outputIndex + sampleOutput.length))
  const capture = /^\d+$/.test(sampleOutput) ? '(\\d+)' : suffix ? '(.+?)' : '(.+)'
  return `${prefix}${capture}${suffix}`
}

function DelayField() {
  return <FloatingField name="delaySeconds" label="Delay trước khi chạy (giây)" type="number" style={STYLES.DEFAULT} />
}

export default function NodeConfigPanel({ selectedNode, onChangeNode, onDeleteNode, workflowOptions }: Props) {
  const [form] = Form.useForm<NodeConfigFormValues>()
  const formValues = Form.useWatch([], { form, preserve: true }) as NodeConfigFormValues | undefined
  const showLegacyWorkflowCycleConfig = Boolean(formValues?.workflowCycle?.links?.length) && !formValues?.workflowCycle?.linkConfigId
  const sampleInput = Form.useWatch('sampleInput', form)
  const sampleOutput = Form.useWatch('sampleOutput', form)
  const selectedBy = Form.useWatch('by', form)
  const selectedScheduleId = Form.useWatch(['workflowCycle', 'scheduleConfigId'], form)
  const { data: providerConfig } = useGetProviderConfigQuery()
  const linkConfigOptions = (providerConfig?.linkConfigs ?? []).map((item) => ({
    label: `${item.name} (${item.links.length} code)`,
    value: item.id,
  }))
  const scheduleConfigOptions = (providerConfig?.scheduleConfigs ?? []).map((item) => ({
    label: `${item.name} (${item.cycleLength} lượt)`,
    value: item.id,
  }))
  const selectedSchedule = providerConfig?.scheduleConfigs?.find((item) => item.id === selectedScheduleId)
  const scheduleGroupOptions = (selectedSchedule?.groups ?? []).map((item) => ({
    label: `${item.name} — lượt ${item.positions}`,
    value: item.id,
  }))
  const selectedNodeRef = useRef(selectedNode)
  const onChangeNodeRef = useRef(onChangeNode)
  const loadedNodeIdRef = useRef<string | null>(null)

  useEffect(() => {
    selectedNodeRef.current = selectedNode
    onChangeNodeRef.current = onChangeNode
  })

  useEffect(() => {
    loadedNodeIdRef.current = null
    form.resetFields()

    if (!selectedNode) {
      return
    }

    form.setFieldsValue({
      actionText: selectedNode.data.actionText || selectedNode.data.label,
      ...(selectedNode.data.config || {}),
    })
    loadedNodeIdRef.current = selectedNode.id

    // Chỉ nạp lại Form khi chuyển sang node khác.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [form, selectedNode?.id])

  useEffect(() => {
    const currentNode = selectedNodeRef.current

    if (!currentNode || loadedNodeIdRef.current !== currentNode.id || !formValues) {
      return
    }

    const currentFormValues = form.getFieldsValue(true) as NodeConfigFormValues

    // useWatch may still hold the previous node's snapshot while a new node is
    // being loaded. Never copy that stale snapshot into the newly selected node.
    if (JSON.stringify(formValues) !== JSON.stringify(currentFormValues)) {
      return
    }

    const { actionText, ...configValues } = currentFormValues

    onChangeNodeRef.current(currentNode.id, {
      actionText: actionText?.trimStart() || '',
      config: {
        ...(currentNode.data.config || {}),
        ...configValues,
      },
    })
  }, [form, formValues])

  useEffect(() => {
    if (selectedNode?.data.type !== 'extract_element') return
    form.setFieldValue('regex', buildExtractionRegex(sampleInput, sampleOutput))
  }, [form, sampleInput, sampleOutput, selectedNode?.data.type])

  if (!selectedNode) {
    return (
      <div className="h-full w-[320px] shrink-0 border-l border-[var(--border-default)] bg-white p-4">
        <div className="text-base font-bold text-[var(--text-primary)]">Cấu hình node</div>

        <div className="mt-4 rounded-xl border border-dashed border-[var(--border-default)] bg-[var(--bg-layout)] p-4 text-sm leading-6 text-[var(--text-tertiary)]">
          Chọn 1 node trong workflow để cấu hình.
        </div>
      </div>
    )
  }

  const nodeType = selectedNode.data.type
  const config = selectedNode.data.config || {}
  const variableType = config.getVariable?.variableType
  const getVariableOptions = variableType?.startsWith('phone')
    ? GET_VARIABLE_OPTIONS.filter((item) => item.value === 'phone' || item.value === 'phone_otp')
    : variableType?.startsWith('gmail')
      ? GET_VARIABLE_OPTIONS.filter((item) => item.value === 'gmail' || item.value === 'gmail_otp')
      : []

  const handleGetVariableTypeChange = (nextVariableType: string) => {
    const selectedOption = getVariableOptions.find((item) => item.value === nextVariableType)

    if (selectedOption) {
      form.setFieldValue('actionText', selectedOption.label)
    }
  }

  const handleChangePhoneConfig = (changePhone: NonNullable<AdbNodeConfig['changePhone']>) => {
    onChangeNode(selectedNode.id, {
      actionText: form.getFieldValue('actionText') || selectedNode.data.actionText || selectedNode.data.label,
      config: {
        ...config,
        changePhone,
      },
    })
  }

  return (
    <div className="flex h-full w-[320px] shrink-0 flex-col border-l border-[var(--border-default)] bg-white">
      <div className="border-b border-[var(--border-default)] p-4">
        <div className="text-base font-bold text-[var(--text-primary)]">Cấu hình node</div>

        <div className="mt-1 text-xs text-[#94A3B8]">{selectedNode.data.label}</div>
      </div>

      <div className="flex-1 overflow-y-auto p-4">
        <Form className="flex flex-col gap-4 [&_.ant-form-item]:mb-0" form={form} layout="vertical">
          <FloatingField name="actionText" label="Nội dung hành động" type="textarea" style={STYLES.DEFAULT} />

          <section className="rounded-xl border border-[#AAD6FF] bg-white p-4">
            {nodeType !== 'start' && nodeType !== 'end' && nodeType !== 'workflow_cycle' && (
              <Form.Item name="isCycleCompletionNode" valuePropName="checked" initialValue={false}>
                <Checkbox>
                  <span className="inline-flex items-center gap-2">
                    Chốt lượt
                    <Tooltip title="Chọn tối đa một node để chốt lượt. Nếu không chọn, hệ thống dùng node Kết thúc của workflow cha; không dùng node của workflow phụ.">
                      <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                    </Tooltip>
                  </span>
                </Checkbox>
              </Form.Item>
            )}

            <Form.Item
              className={nodeType !== 'start' && nodeType !== 'end' && nodeType !== 'workflow_cycle' ? 'mt-4' : undefined}
              name="notifyTelegramOnError"
              valuePropName="checked"
              initialValue={false}
            >
              <Checkbox>
                <span className="inline-flex items-center gap-2">
                  {nodeType === 'workflow_cycle'
                    ? 'Thống kê Telegram mỗi lượt'
                    : 'Báo Telegram khi lỗi'}
                  <Tooltip
                    title={
                      nodeType === 'workflow_cycle'
                        ? 'Gửi toàn bộ tiến độ link sau mỗi lượt thành công; chỉ báo lỗi khi vòng lặp dừng vì đạt số lỗi liên tiếp.'
                        : 'Chỉ gửi khi chính node này thất bại và Telegram đã được cấu hình ở server.'
                    }
                  >
                    <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                  </Tooltip>
                </span>
              </Checkbox>
            </Form.Item>

            {nodeType !== 'workflow_cycle' && (
              <>
                <Form.Item className="mt-4" name="retryUntilSuccess" valuePropName="checked" initialValue={false}>
                  <Checkbox>
                    <span className="inline-flex items-center gap-2">
                      Tự thử lại khi lỗi
                      <Tooltip title="Node có retry: chạy hết số retry, chờ 10 giây rồi reset bộ đếm và chạy lại. Node không có retry: lỗi một lần, chờ 10 giây rồi chạy lại. Lặp tới khi thành công hoặc workflow bị dừng.">
                        <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                      </Tooltip>
                    </span>
                  </Checkbox>
                </Form.Item>
              </>
            )}
          </section>

          {nodeType === 'start_app' && (
            <div className="flex flex-col gap-4">
              <FloatingField name="packageName" label="Package Name" required style={STYLES.DEFAULT} />

              <FloatingField name="activityName" label="Activity Name" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'touch' && (
            <div className="grid grid-cols-2 gap-3">
              <FloatingField name="x" label="X" type="number" style={STYLES.DEFAULT} />

              <FloatingField name="y" label="Y" type="number" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'click_element' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Click theo text, resource-id, content-desc hoặc xpath từ Appium Inspector / uiautomator dump.
              </div>

              <FloatingField name="by" label="Find By" type="select" options={clickByOptions} style={STYLES.DEFAULT} />

              <SelectorHelp by={selectedBy} />

              <FloatingField name="value" label="Value" type="textarea" style={STYLES.DEFAULT} />

              <FloatingField
                name="timeoutSeconds"
                label="Thời gian thử tìm mỗi vị trí (giây)"
                type="number"
                rules={[
                  {
                    type: 'number',
                    min: 1,
                    message: 'Timeout phải lớn hơn hoặc bằng 1 giây',
                  },
                ]}
                style={STYLES.DEFAULT}
              />

              <Form.Item name="autoScroll" valuePropName="checked" initialValue={false}>
                <Checkbox>
                  <span className="inline-flex items-center gap-2">
                    Tự cuộn xuống khi chưa tìm thấy
                    <Tooltip title="Hệ thống thử tìm hết thời gian ở vị trí hiện tại, sau đó mới cuộn một lượt và thử tìm lại.">
                      <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                    </Tooltip>
                  </span>
                </Checkbox>
              </Form.Item>

              <FloatingField
                name="maxScrollAttempts"
                label="Số lần cuộn tối đa"
                type="number"
                rules={[{ type: 'number', min: 1, max: 20, message: 'Số lần cuộn phải từ 1 đến 20' }]}
                style={STYLES.DEFAULT}
              />
            </div>
          )}

          {nodeType === 'type_text' && <FloatingField name="text" label="Text" type="textarea" style={STYLES.DEFAULT} />}

          {nodeType === 'swipe' && (
            <div className="flex flex-col gap-4">
              <div className="grid grid-cols-2 gap-3">
                <FloatingField name="x1" label="X1" type="number" style={STYLES.DEFAULT} />

                <FloatingField name="y1" label="Y1" type="number" style={STYLES.DEFAULT} />

                <FloatingField name="x2" label="X2" type="number" style={STYLES.DEFAULT} />

                <FloatingField name="y2" label="Y2" type="number" style={STYLES.DEFAULT} />
              </div>

              <FloatingField name="duration" label="Duration milliseconds" type="number" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'press_key' && <FloatingField name="keyCode" label="Key Code" type="number" style={STYLES.DEFAULT} />}

          {nodeType === 'shell' && <FloatingField name="command" label="Shell Command" type="textarea" style={STYLES.DEFAULT} />}

          {nodeType === 'api_request' && (
            <div className="flex flex-col gap-4">
              <FloatingField name={['api', 'method']} label="Method" type="select" options={apiMethodOptions} style={STYLES.DEFAULT} />

              <FloatingField name={['api', 'url']} label="API URL" style={STYLES.DEFAULT} />

              <div className="rounded-xl border border-[var(--border-default)] bg-white p-3">
                <div className="mb-3 text-sm font-semibold text-[var(--text-secondary)]">Headers</div>

                <Form.List name={['api', 'headers']}>
                  {(fields, { add, remove }) => (
                    <div className="flex flex-col gap-3">
                      {fields.map((field) => (
                        <div
                          key={field.key}
                          className="flex flex-col gap-3 rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3"
                        >
                          <FloatingField
                            name={[field.name, 'key']}
                            watchName={['api', 'headers', field.name, 'key']}
                            label="Header key"
                            style={STYLES.DEFAULT}
                          />

                          <FloatingField
                            name={[field.name, 'value']}
                            watchName={['api', 'headers', field.name, 'value']}
                            label="Header value"
                            style={STYLES.DEFAULT}
                          />

                          <button
                            type="button"
                            onClick={() => remove(field.name)}
                            className="h-9 w-full rounded-xl border border-[#7F1D1D] bg-[#2A1111] px-3 text-xs font-semibold text-[#FCA5A5]"
                          >
                            Xoá header
                          </button>
                        </div>
                      ))}

                      <button
                        type="button"
                        onClick={() =>
                          add({
                            key: '',
                            value: '',
                          })
                        }
                        className="h-10 rounded-xl border border-blue-200 bg-blue-50 text-sm font-semibold text-blue-700 hover:bg-blue-100"
                      >
                        + Thêm header
                      </button>
                    </div>
                  )}
                </Form.List>
              </div>

              <FloatingField name={['api', 'body']} label="Body JSON" type="textarea" style={STYLES.DEFAULT} />

              <FloatingField name={['api', 'saveAs']} label="Save As" style={STYLES.DEFAULT} />

              <FloatingField name={['api', 'responsePath']} label="Response Path" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'set_variable' && (
            <div className="flex flex-col gap-4">
              <FloatingField name={['variable', 'variableName']} label="Variable Name" style={STYLES.DEFAULT} />

              <FloatingField name={['variable', 'value']} label="Value" type="textarea" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'extract_element' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Tìm phần tử như node Click Element, đọc nguyên text rồi tự tạo regex từ dữ liệu mẫu và kết quả mong muốn.
              </div>

              <FloatingField name="by" label="Find By" type="select" options={clickByOptions} required style={STYLES.DEFAULT} />
              <SelectorHelp by={selectedBy} />
              <FloatingField name="value" label="Từ hoặc selector nhận diện" type="textarea" required style={STYLES.DEFAULT} />
              <FloatingField name="sampleInput" label="Dữ liệu mẫu (ví dụ: ID: 123456)" type="textarea" required style={STYLES.DEFAULT} />
              <FloatingField
                name="sampleOutput"
                label="Kết quả mẫu muốn lấy (ví dụ: 123456)"
                required
                rules={[
                  {
                    validator: (_, value) =>
                      !value || !sampleInput || sampleInput.includes(value)
                        ? Promise.resolve()
                        : Promise.reject(new Error('Kết quả mẫu phải nằm trong dữ liệu mẫu')),
                  },
                ]}
                style={STYLES.DEFAULT}
              />
              <FloatingField name="regex" label="Regex tự sinh" type="textarea" style={STYLES.DEFAULT} />
              <FloatingField name="saveAs" label="Tên biến lưu (ví dụ: customerId)" required style={STYLES.DEFAULT} />
              <FloatingField name="timeoutSeconds" label="Timeout tìm phần tử (giây)" type="number" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'get_variable' && getVariableOptions.length > 0 && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Chỉ chọn tác vụ cần chạy. Provider và API key sẽ được BE tự ưu tiên theo cấu hình.
              </div>

              <FloatingField
                name={['getVariable', 'variableType']}
                label="Tác vụ"
                type="select"
                options={getVariableOptions}
                onChange={handleGetVariableTypeChange}
                required
                style={STYLES.DEFAULT}
              />
            </div>
          )}

          {nodeType === 'random_text' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Random text/password và lưu vào biến workflow. Node Type Text có thể dùng {'{{password}}'}.
              </div>

              <FloatingField name={['randomText', 'variableName']} label="Variable Name" style={STYLES.DEFAULT} />

              <FloatingField
                name={['randomText', 'mode']}
                label="Mode"
                type="select"
                options={randomTextModeOptions}
                style={STYLES.DEFAULT}
              />

              <div className="grid grid-cols-2 gap-3">
                <FloatingField name={['randomText', 'minYear']} label="Min Year" type="number" style={STYLES.DEFAULT} />

                <FloatingField name={['randomText', 'maxYear']} label="Max Year" type="number" style={STYLES.DEFAULT} />
              </div>

              <FloatingField
                name={['randomText', 'numberLength']}
                label="Number Length"
                type="number"
                rules={[
                  {
                    type: 'number',
                    min: 1,
                    message: 'Độ dài phải lớn hơn hoặc bằng 1',
                  },
                ]}
                style={STYLES.DEFAULT}
              />
            </div>
          )}

          {nodeType === 'captcha' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Ghi âm CAPTCHA tiếng Anh từ thiết bị, giải bằng Whisper và lưu text vào biến workflow.
              </div>

              <FloatingField
                name={['captcha', 'variableName']}
                label="Variable Name"
                required
                style={STYLES.DEFAULT}
              />

              <FloatingField
                name={['captcha', 'timeLimitSeconds']}
                label="Thời gian ghi âm (giây)"
                type="number"
                rules={[{ type: 'number', min: 1, message: 'Thời gian phải lớn hơn hoặc bằng 1 giây' }]}
                style={STYLES.DEFAULT}
              />
            </div>
          )}

          {nodeType === 'open_web' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Nhập URL dạng https://domain.com/?code={'{{linkCode}}'}. Nếu không chạy qua vòng lặp, mã fallback sẽ được gán vào biến
                linkCode.
              </div>

              <FloatingField name={['openWeb', 'url']} label="Link URL" required style={STYLES.DEFAULT} />
              <FloatingField name={['openWeb', 'fallbackCode']} label="Mã fallback" style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'random_link' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Node chọn code và lưu cố định vào biến linkCode, không tự mở web. Mỗi code có quota và dữ liệu riêng trong file của ngày
                hiện tại. Khi tất cả code đủ quota, điện thoại tiếp theo tự dừng.
              </div>
              <FloatingField
                name={['randomQuotaLink', 'mode']}
                label="Cách chọn code"
                type="select"
                options={[
                  { label: 'Ngẫu nhiên theo quota còn lại', value: 'random' },
                  { label: 'Tuần tự: đủ code 1 rồi đến code 2', value: 'sequential' },
                ]}
                required
                style={STYLES.DEFAULT}
              />

              <Form.List name={['randomQuotaLink', 'links']}>
                {(fields, { add, remove }) => (
                  <div className="flex flex-col gap-3">
                    {fields.map((field, index) => (
                      <section key={field.key} className="flex flex-col gap-4 rounded-xl border border-[#AAD6FF] bg-white p-4">
                        <div className="text-sm font-semibold text-[var(--text-primary)]">Code {index + 1}</div>
                        <FloatingField
                          name={[field.name, 'url']}
                          watchName={['randomQuotaLink', 'links', field.name, 'url']}
                          label="Code"
                          required
                          style={STYLES.DEFAULT}
                        />
                        <FloatingField
                          name={[field.name, 'target']}
                          watchName={['randomQuotaLink', 'links', field.name, 'target']}
                          label="Số tài khoản"
                          type="number"
                          required
                          rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]}
                          style={STYLES.DEFAULT}
                        />
                        <GradientButton variant="danger" onClick={() => remove(field.name)}>
                          Xóa code
                        </GradientButton>
                      </section>
                    ))}
                    <GradientButton variant="secondary" onClick={() => add({ url: '', target: 1 })}>
                      + Thêm code
                    </GradientButton>
                  </div>
                )}
              </Form.List>
            </div>
          )}

          {nodeType === 'workflow_cycle' && (
            <div className="flex flex-col gap-4">
              <div className="inline-flex items-center gap-2 text-sm font-semibold text-[var(--text-secondary)]">
                Hướng dẫn vòng lặp
                <Tooltip title="Mỗi device tự lấy lượt tiếp theo và chọn workflow theo vị trí trong chu kỳ. Có thể chọn một node Chốt lượt; nếu bỏ trống hệ thống dùng node Kết thúc của workflow cha.">
                  <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                </Tooltip>
              </div>
              <FloatingField
                name={['workflowCycle', 'mode']}
                label="Cách chọn code"
                type="select"
                options={[
                  { label: 'Ngẫu nhiên', value: 'random' },
                  { label: 'Tuần tự', value: 'sequential' },
                ]}
                style={STYLES.DEFAULT}
              />
              <FloatingField
                name={['workflowCycle', 'maxConsecutiveErrors']}
                label="Dừng sau số lỗi liên tiếp"
                type="number"
                required
                style={STYLES.DEFAULT}
              />
              <div className="flex flex-col gap-4 rounded-xl border border-[#AAD6FF] bg-white p-4">
                <div>
                  <div className="text-sm font-bold text-[var(--text-primary)]">Nguồn code và lịch lượt</div>
                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">
                    Code/quota và tên lượt lấy từ ProviderConfigPage; node này chỉ chọn cấu hình và gán workflow.
                  </div>
                </div>
                <FloatingField
                  name={['workflowCycle', 'linkConfigId']}
                  label="Bộ code"
                  type="select"
                  options={linkConfigOptions}
                  required
                  style={STYLES.DEFAULT}
                />
                <FloatingField
                  name={['workflowCycle', 'scheduleConfigId']}
                  label="Mẫu lượt"
                  type="select"
                  options={scheduleConfigOptions}
                  required
                  style={STYLES.DEFAULT}
                />
              </div>

              <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                <div>
                  <div className="text-sm font-bold">Phân công workflow</div>
                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">Workflow mặc định chạy ở các lượt không có quy tắc riêng.</div>
                </div>
                <FloatingField
                  name={['workflowCycle', 'defaultWorkflowId']}
                  label="Workflow mặc định"
                  type="select"
                  options={workflowOptions}
                  required
                  style={STYLES.DEFAULT}
                />
                <div className="border-t border-[#AAD6FF] pt-4">
                  <div className="text-sm font-bold">Workflow theo tên lượt</div>
                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">Chọn tên lượt từ mẫu rồi gán workflow cần chạy.</div>
                </div>
                <Form.List name={['workflowCycle', 'rules']}>
                  {(ruleFields, { add, remove }) => (
                    <div className="flex flex-col gap-3">
                      {ruleFields.map((ruleField) => (
                        <div key={ruleField.key} className="flex flex-col gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
                          <FloatingField
                            name={[ruleField.name, 'scheduleGroupId']}
                            watchName={['workflowCycle', 'rules', ruleField.name, 'scheduleGroupId']}
                            label="Tên lượt"
                            type="select"
                            options={scheduleGroupOptions}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[ruleField.name, 'workflowId']}
                            watchName={['workflowCycle', 'rules', ruleField.name, 'workflowId']}
                            label="Workflow"
                            type="select"
                            options={workflowOptions}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <GradientButton variant="danger" onClick={() => remove(ruleField.name)}>
                            Xóa quy tắc
                          </GradientButton>
                        </div>
                      ))}
                      <GradientButton
                        variant="secondary"
                        disabled={!selectedSchedule}
                        onClick={() => add({ scheduleGroupId: '', workflowId: '' })}
                      >
                        + Gán workflow cho tên lượt
                      </GradientButton>
                    </div>
                  )}
                </Form.List>
              </div>

              <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                <div className="inline-flex items-center gap-2">
                  <div className="text-sm font-bold">Workflow kích hoạt theo node</div>
                  <Tooltip title="Khi đúng node type hoàn thành ở tên lượt đã chọn, hệ thống ghi nhận điều kiện. Workflow phụ chỉ chạy sau khi toàn bộ workflow cha kết thúc.">
                    <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                  </Tooltip>
                </div>
                <Form.List name={['workflowCycle', 'afterRules']}>
                  {(ruleFields, { add, remove }) => (
                    <div className="flex flex-col gap-3">
                      {ruleFields.map((ruleField) => (
                        <div key={ruleField.key} className="flex flex-col gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
                          <FloatingField
                            name={[ruleField.name, 'scheduleGroupId']}
                            watchName={['workflowCycle', 'afterRules', ruleField.name, 'scheduleGroupId']}
                            label="Tên lượt"
                            type="select"
                            options={scheduleGroupOptions}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[ruleField.name, 'triggerNodeType']}
                            watchName={['workflowCycle', 'afterRules', ruleField.name, 'triggerNodeType']}
                            label="Chạy sau node type"
                            type="select"
                            options={triggerNodeTypeOptions}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[ruleField.name, 'workflowId']}
                            watchName={['workflowCycle', 'afterRules', ruleField.name, 'workflowId']}
                            label="Workflow chạy sau"
                            type="select"
                            options={workflowOptions}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <GradientButton variant="danger" onClick={() => remove(ruleField.name)}>
                            Xóa workflow sau
                          </GradientButton>
                        </div>
                      ))}
                      <GradientButton
                        variant="secondary"
                        disabled={!selectedSchedule}
                        onClick={() => add({ scheduleGroupId: '', triggerNodeType: 'save_data', workflowId: '' })}
                      >
                        + Thêm workflow kích hoạt theo node
                      </GradientButton>
                    </div>
                  )}
                </Form.List>
              </div>
              {showLegacyWorkflowCycleConfig && (
                <div>
                  <Form.List name={['workflowCycle', 'links']}>
                    {(linkFields, { add: addLink, remove: removeLink }) => (
                      <div className="flex flex-col gap-4">
                        {linkFields.map((linkField, linkIndex) => (
                          <section key={linkField.key} className="flex flex-col gap-4 rounded-xl border border-[#AAD6FF] bg-white p-4">
                            <div className="text-sm font-bold">Link {linkIndex + 1}</div>
                            <FloatingField
                              name={[linkField.name, 'url']}
                              watchName={['workflowCycle', 'links', linkField.name, 'url']}
                              label="Giá trị link"
                              required
                              style={STYLES.DEFAULT}
                            />
                            <FloatingField
                              name={[linkField.name, 'target']}
                              watchName={['workflowCycle', 'links', linkField.name, 'target']}
                              label="Quota"
                              type="number"
                              required
                              style={STYLES.DEFAULT}
                            />
                            <FloatingField
                              name={[linkField.name, 'scheduleId']}
                              watchName={['workflowCycle', 'links', linkField.name, 'scheduleId']}
                              label="Mẫu lượt"
                              type="select"
                              options={scheduleConfigOptions}
                              required
                              style={STYLES.DEFAULT}
                            />
                            <FloatingField
                              name={[linkField.name, 'defaultWorkflowId']}
                              watchName={['workflowCycle', 'links', linkField.name, 'defaultWorkflowId']}
                              label="Workflow mặc định"
                              type="select"
                              options={workflowOptions}
                              required
                              style={STYLES.DEFAULT}
                            />
                            <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                              <div>
                                <div className="text-xs font-semibold text-[var(--text-secondary)]">Gán workflow cho tên lượt</div>
                                <div className="mt-1 text-xs text-[var(--text-tertiary)]">
                                  Tên lượt và vị trí lấy từ mẫu đã chọn; workflow vẫn được cấu hình riêng tại node này.
                                </div>
                              </div>
                              <Form.List name={[linkField.name, 'rules']}>
                                {(ruleFields, { add, remove }) => (
                                  <div className="flex flex-col gap-3">
                                    {ruleFields.map((ruleField) => (
                                      <div key={ruleField.key} className="flex flex-col gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
                                        <FloatingField
                                          name={[ruleField.name, 'positions']}
                                          watchName={['workflowCycle', 'links', linkField.name, 'rules', ruleField.name, 'positions']}
                                          label="Tên lượt"
                                          type="select"
                                          options={scheduleGroupOptions}
                                          required
                                          style={STYLES.DEFAULT}
                                        />
                                        <FloatingField
                                          name={[ruleField.name, 'workflowId']}
                                          watchName={['workflowCycle', 'links', linkField.name, 'rules', ruleField.name, 'workflowId']}
                                          label="Workflow"
                                          type="select"
                                          options={workflowOptions}
                                          required
                                          style={STYLES.DEFAULT}
                                        />
                                        <GradientButton variant="danger" onClick={() => remove(ruleField.name)}>
                                          Xóa quy tắc
                                        </GradientButton>
                                      </div>
                                    ))}
                                    <GradientButton variant="secondary" onClick={() => add({ positions: '', workflowId: '' })}>
                                      + Gán workflow cho tên lượt
                                    </GradientButton>
                                  </div>
                                )}
                              </Form.List>
                            </div>
                            <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                              <div className="text-xs font-semibold text-[var(--text-secondary)]">
                                Workflow gọi sau khi một node type chạy thành công
                              </div>
                              <Form.List name={[linkField.name, 'afterRules']}>
                                {(ruleFields, { add, remove }) => (
                                  <div className="flex flex-col gap-3">
                                    {ruleFields.map((ruleField) => (
                                      <div key={ruleField.key} className="flex flex-col gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
                                        <FloatingField
                                          name={[ruleField.name, 'positions']}
                                          watchName={['workflowCycle', 'links', linkField.name, 'afterRules', ruleField.name, 'positions']}
                                          label="Các lượt"
                                          required
                                          style={STYLES.DEFAULT}
                                        />
                                        <FloatingField
                                          name={[ruleField.name, 'triggerNodeType']}
                                          watchName={[
                                            'workflowCycle',
                                            'links',
                                            linkField.name,
                                            'afterRules',
                                            ruleField.name,
                                            'triggerNodeType',
                                          ]}
                                          label="Chạy sau node type"
                                          type="select"
                                          options={triggerNodeTypeOptions}
                                          required
                                          style={STYLES.DEFAULT}
                                        />
                                        <FloatingField
                                          name={[ruleField.name, 'workflowId']}
                                          watchName={['workflowCycle', 'links', linkField.name, 'afterRules', ruleField.name, 'workflowId']}
                                          label="Workflow chạy sau"
                                          type="select"
                                          options={workflowOptions}
                                          required
                                          style={STYLES.DEFAULT}
                                        />
                                        <GradientButton variant="danger" onClick={() => remove(ruleField.name)}>
                                          Xóa workflow sau
                                        </GradientButton>
                                      </div>
                                    ))}
                                    <GradientButton
                                      variant="secondary"
                                      onClick={() => add({ positions: '', triggerNodeType: 'save_data', workflowId: '' })}
                                    >
                                      + Thêm workflow kích hoạt theo node
                                    </GradientButton>
                                  </div>
                                )}
                              </Form.List>
                            </div>
                            <div className="border-t border-[#AAD6FF] pt-4">
                              <GradientButton className="w-full" variant="danger" onClick={() => removeLink(linkField.name)}>
                                Xóa code
                              </GradientButton>
                            </div>
                          </section>
                        ))}
                        <GradientButton
                          variant="secondary"
                          onClick={() =>
                            addLink({
                              url: '',
                              target: 1,
                              scheduleId: '',
                              cycleLength: 20,
                              defaultWorkflowId: '',
                              rules: [],
                              afterRules: [],
                            })
                          }
                        >
                          + Thêm code
                        </GradientButton>
                      </div>
                    )}
                  </Form.List>
                </div>
              )}
            </div>
          )}

          {nodeType === 'save_data' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Lưu giá trị của biến vào file tiến độ chung rồi cộng một lượt cho link. Dữ liệu có thể là ID, username, mã tài khoản hoặc
                bất kỳ giá trị nào lấy từ node trước.
              </div>
              <FloatingField name={['saveData', 'variableName']} label="Tên biến cần lưu" required style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'install_app' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Nhập đường dẫn APK trong thư mục Resources. Ví dụ APK/fb.apk. Hệ thống sẽ chờ ADB trả về Success rồi mới chạy node tiếp.
              </div>

              <FloatingField name={['installApp', 'apkPath']} label="Đường dẫn APK" required style={STYLES.DEFAULT} />
            </div>
          )}

          {nodeType === 'set_proxy' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Nhập proxy dạng host:port, sử dụng biến {'{{proxy}}'}, nhập :0 để xoá proxy hoặc bỏ trống để lấy tự động từ provider.
              </div>

              <FloatingField name={['setProxy', 'proxy']} label="Proxy" style={STYLES.DEFAULT} />
            </div>
          )}

          {(nodeType === 'start' || nodeType === 'end') && (
            <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-4 text-sm leading-6 text-[var(--text-tertiary)]">
              Node này chỉ cần nội dung hành động, không có cấu hình ADB.
            </div>
          )}

          {nodeType !== 'start' && nodeType !== 'end' && <DelayField />}
          {nodeType === 'workflow_cycle' && (
            <FloatingField
              name={['workflowCycle', 'delayBetweenCyclesSeconds']}
              label="Chờ trước khi chạy lượt tiếp theo (giây)"
              type="number"
              style={STYLES.DEFAULT}
            />
          )}
        </Form>

        {nodeType === 'change_phone' && (
          <div className="mt-4">
            <ChangePhoneConfig value={config.changePhone} onChange={handleChangePhoneConfig} />
          </div>
        )}
      </div>

      {nodeType !== 'start' && (
        <div className="border-t border-[var(--border-default)] p-4">
          <GradientButton className="w-full" onClick={() => onDeleteNode(selectedNode.id)}>
            Xoá node
          </GradientButton>
        </div>
      )}
    </div>
  )
}
