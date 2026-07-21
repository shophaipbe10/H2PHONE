import { Form } from 'antd'
import { useEffect, useRef } from 'react'
import type { Node } from '@xyflow/react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import type { AdbFlowNodeData, AdbNodeConfig } from '../../../../types/workFlow.type'
import ChangePhoneConfig from './ChangePhoneConfig'
import { GET_VARIABLE_OPTIONS } from '../../constants'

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

const buildExtractionRegex = (sampleInput?: string, sampleOutput?: string) => {
  if (!sampleInput || !sampleOutput) return ''
  const outputIndex = sampleInput.indexOf(sampleOutput)
  if (outputIndex < 0) return ''
  const escapeRegex = (value: string) => value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
  const prefix = escapeRegex(sampleInput.slice(0, outputIndex))
  const suffix = escapeRegex(sampleInput.slice(outputIndex + sampleOutput.length))
  const capture = /^\d+$/.test(sampleOutput) ? '(\\d+)' : '(.+?)'
  return `${prefix}${capture}${suffix}`
}

function DelayField() {
  return <FloatingField name="delaySeconds" label="Delay trước khi chạy (giây)" type="number" style={STYLES.DEFAULT} />
}

export default function NodeConfigPanel({ selectedNode, onChangeNode, onDeleteNode }: Props) {
  const [form] = Form.useForm<NodeConfigFormValues>()
  const formValues = Form.useWatch([], { form, preserve: true }) as NodeConfigFormValues | undefined
  const sampleInput = Form.useWatch('sampleInput', form)
  const sampleOutput = Form.useWatch('sampleOutput', form)
  const selectedBy = Form.useWatch('by', form)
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
    if (selectedNode?.data.type !== 'extract_element_text') return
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
                label="Timeout tìm phần tử (giây)"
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

          {nodeType === 'extract_element_text' && (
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

          {nodeType === 'open_web' && (
            <div className="flex flex-col gap-4">
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                Nhập link URL cần mở trên thiết bị. Có thể sử dụng biến workflow như {'{{link}}'}.
              </div>

              <FloatingField name={['openWeb', 'url']} label="Link URL" required style={STYLES.DEFAULT} />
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
