import { Checkbox, Form, Radio, Tooltip } from 'antd'
import { DeleteOutlined, HolderOutlined, QuestionCircleOutlined } from '@ant-design/icons'
import { DragDropProvider } from '@dnd-kit/react'
import { isSortable, useSortable } from '@dnd-kit/react/sortable'
import { useDeferredValue, useEffect, useMemo, useRef, type Ref, type ReactNode } from 'react'
import type { Node } from '@xyflow/react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import type { AdbFlowNodeData, AdbNodeConfig } from '../../../../types/workFlow.type'
import ChangePhoneConfig from './ChangePhoneConfig'
import { GET_VARIABLE_OPTIONS } from '../../constants'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'
import {
  apiMethodOptions,
  buildExtractionRegex,
  clickByOptions,
  DelayField,
  NodeBehaviorOptions,
  randomTextModeOptions,
  SelectorHelp,
} from './NodeConfigCommon'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { isDeepEqual } from '@/utils/isDeepEqual'
import { normalizeJoinFlowConfig } from '../../helper'

type WorkflowNode = Node<AdbFlowNodeData, 'adbNode'>

function SortableJoinedFlow({
  id,
  index,
  children,
}: {
  id: string
  index: number
  children: (handleRef: Ref<HTMLButtonElement>) => ReactNode
}) {
  const { ref, handleRef, isDragging, isDropTarget } = useSortable({ id, index, group: 'joined-flows' })
  return (
    <div
      ref={ref}
      className={`${isDragging ? 'relative z-10 opacity-90' : ''} ${isDropTarget ? 'rounded-xl ring-2 ring-blue-500 ring-offset-2' : ''}`}
    >
      {children(handleRef as Ref<HTMLButtonElement>)}
    </div>
  )
}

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

export default function NodeConfigPanel({ selectedNode, onChangeNode, onDeleteNode, workflowOptions }: Props) {
  const [form] = Form.useForm<NodeConfigFormValues>()
  const { confirmDelete } = useDeleteConfirmAction()
  const formValues = Form.useWatch([], { form, preserve: true }) as NodeConfigFormValues | undefined
  const deferredFormValues = useDeferredValue(formValues)
  const showLegacyWorkflowCycleConfig = Boolean(formValues?.workflowCycle?.links?.length) && !formValues?.workflowCycle?.codeConfigId
  const sampleInput = Form.useWatch('sampleInput', form)
  const sampleOutput = Form.useWatch('sampleOutput', form)
  const selectedBy = Form.useWatch('by', form)
  const repeatStopBy = Form.useWatch(['repeatRecaptcha', 'stopBy'], form)
  const restartCycleOnError = Form.useWatch('restartCycleOnError', form)
  const stopAllLoopsOnError = Form.useWatch('stopAllLoopsOnError', form)
  const proxyAction = Form.useWatch(['proxy', 'action'], form)
  const retryClickBy = Form.useWatch(['repeatRecaptcha', 'retryClickBy'], form)
  const pressBackBeforeRetry = Form.useWatch(['repeatRecaptcha', 'pressBackBeforeRetry'], form)
  const selectedScheduleId = Form.useWatch(['workflowCycle', 'scheduleConfigId'], form)
  const selectedCodeConfigId = Form.useWatch(['workflowCycle', 'codeConfigId'], form)
  const enableChildWorkflowTrigger = Form.useWatch(['workflowCycle', 'enableChildWorkflowTrigger'], form)
  const autoRestartAfterErrors = Form.useWatch(['workflowCycle', 'autoRestartAfterErrors'], form)
  const defaultRunType = Form.useWatch(['workflowCycle', 'defaultRunType'], form)
  const { data: providerConfig } = useGetProviderConfigQuery(undefined, {
    skip: selectedNode?.data.type !== 'workflow_cycle',
  })
  const codeConfigOptions = useMemo(
    () => (providerConfig?.codeConfigs ?? []).map((item) => ({ label: `${item.name} (${item.codes.length} code)`, value: item.id })),
    [providerConfig?.codeConfigs],
  )
  const scheduleConfigOptions = useMemo(
    () => (providerConfig?.scheduleConfigs ?? []).map((item) => ({ label: `${item.name} (${item.cycleLength} lượt)`, value: item.id })),
    [providerConfig?.scheduleConfigs],
  )
  const selectedSchedule = providerConfig?.scheduleConfigs?.find((item) => item.id === selectedScheduleId)
  const selectedCodeConfig = providerConfig?.codeConfigs?.find((item) => item.id === selectedCodeConfigId)
  const codeOptions = (selectedCodeConfig?.codes ?? [])
    .filter((item) => item.enabled && item.value.trim())
    .map((item) => ({ label: item.value, value: item.value }))
  const scheduleGroupOptions = useMemo(
    () => (selectedSchedule?.groups ?? []).map((item) => ({ label: `${item.name} — lượt ${item.positions}`, value: item.id })),
    [selectedSchedule?.groups],
  )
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

    const storedConfig =
      selectedNode.data.type === 'join_flow' ? normalizeJoinFlowConfig(selectedNode.data.config || {}) : selectedNode.data.config || {}
    const legacyCaptchaConfig = storedConfig.captcha as (typeof storedConfig.captcha & { failOnEmpty?: boolean }) | undefined
    const captchaConfig = legacyCaptchaConfig ? { ...legacyCaptchaConfig } : undefined
    if (captchaConfig) delete captchaConfig.failOnEmpty
    form.setFieldsValue({
      actionText: selectedNode.data.actionText || selectedNode.data.label,
      ...storedConfig,
      ...(storedConfig.stopAllLoopsOnError ? { restartCycleOnError: false, retryUntilSuccess: false } : {}),
      ...(selectedNode.data.type === 'captcha'
        ? {
            captcha: captchaConfig,
            restartCycleOnError: storedConfig.stopAllLoopsOnError
              ? false
              : storedConfig.restartCycleOnError || legacyCaptchaConfig?.failOnEmpty || false,
          }
        : {}),
      ...(selectedNode.data.type === 'workflow_cycle' && storedConfig.workflowCycle
        ? {
            workflowCycle: {
              ...storedConfig.workflowCycle,
              rules: storedConfig.workflowCycle.rules?.map((rule) => ({
                ...rule,
                codeValue: rule.codeValue?.trim() || '__all_codes__',
              })),
            },
          }
        : {}),
      ...(selectedNode.data.type === 'connect_wifi'
        ? {
            connectWifi: {
              checkInternetAndReboot: true,
              rebootAfterConsecutiveFailures: 2,
              ...storedConfig.connectWifi,
            },
          }
        : {}),
    })
    loadedNodeIdRef.current = selectedNode.id

    // Chỉ nạp lại Form khi chuyển sang node khác.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [form, selectedNode?.id])

  useEffect(() => {
    const currentNode = selectedNodeRef.current

    if (!currentNode || loadedNodeIdRef.current !== currentNode.id || !deferredFormValues) {
      return
    }

    const currentFormValues = form.getFieldsValue(true) as NodeConfigFormValues

    // useWatch may still hold the previous node's snapshot while a new node is
    // being loaded. Never copy that stale snapshot into the newly selected node.
    if (!isDeepEqual(deferredFormValues, currentFormValues)) {
      return
    }

    const { actionText, ...configValues } = currentFormValues

    const nextConfig = { ...(currentNode.data.config || {}), ...configValues }
    onChangeNodeRef.current(currentNode.id, {
      actionText: actionText?.trimStart() || '',
      config: currentNode.data.type === 'join_flow' ? normalizeJoinFlowConfig(nextConfig) : nextConfig,
    })
  }, [deferredFormValues, form])

  useEffect(() => {
    if (selectedNode?.data.type !== 'extract_element') return
    form.setFieldValue('regex', buildExtractionRegex(sampleInput, sampleOutput))
  }, [form, sampleInput, sampleOutput, selectedNode?.data.type])

  if (!selectedNode) {
    return (
      <div className="h-[180px] w-full shrink-0 border-t border-[var(--border-default)] bg-white p-4 2xl:h-full 2xl:w-[320px] 2xl:border-l 2xl:border-t-0">
        <div className="text-base font-bold text-[var(--text-primary)]">Cấu hình bước</div>

        <div className="mt-4 rounded-xl border border-dashed border-[var(--border-default)] bg-[var(--bg-layout)] p-4 text-sm leading-6 text-[var(--text-tertiary)]">
          Chọn một bước trong luồng chạy để cấu hình.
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
    <>
      <div className="flex h-[460px] w-full shrink-0 flex-col border-t border-[var(--border-default)] bg-white 2xl:h-full 2xl:w-[320px] 2xl:border-l 2xl:border-t-0">
        <div className="border-b border-[var(--border-default)] p-4">
          <div className="text-base font-bold text-[var(--text-primary)]">Cấu hình bước</div>

          <div className="mt-1 text-xs text-[#94A3B8]">{selectedNode.data.label}</div>
        </div>

        <div className="flex-1 overflow-y-auto p-4">
          <Form className="flex flex-col gap-4 [&_.ant-form-item]:mb-0" form={form} layout="vertical">
            <FloatingField name="actionText" label="Nội dung hành động" type="textarea" style={STYLES.DEFAULT} />

            {nodeType !== 'workflow_cycle' && nodeType !== 'repeat_recaptcha' && nodeType !== 'join_flow' && (
              <NodeBehaviorOptions nodeType={nodeType} />
            )}

            {nodeType === 'join_flow' && (
              <div className="flex flex-col gap-4 rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3">
                <p className="m-0 text-sm text-[var(--text-secondary)]">
                  Các flow chạy lần lượt từ trên xuống. Flow trước hoàn thành thì flow sau mới bắt đầu. Nếu dùng luồng con theo bước, chỉ
                  đặt một mốc chạy luồng con trong chuỗi.
                </p>
                <Form.List name={['joinFlow', 'workflowIds']}>
                  {(fields, { add, remove, move }) => (
                    <div className="flex flex-col gap-3">
                      <DragDropProvider
                        onDragEnd={(event) => {
                          if (event.canceled) return
                          const { source } = event.operation
                          if (isSortable(source) && source.initialIndex !== source.index) move(source.initialIndex, source.index)
                        }}
                      >
                        <div className="flex flex-col gap-3">
                          {fields.map((field, index) => (
                            <SortableJoinedFlow key={field.key} id={`joined-flow-${field.key}`} index={index}>
                              {(handleRef) => (
                                <div className="flex flex-col gap-2 rounded-xl border border-[var(--border-default)] bg-white p-3">
                                  <div className="flex items-center justify-between">
                                    <button
                                      ref={handleRef}
                                      type="button"
                                      aria-label={`Kéo để sắp xếp Flow ${index + 1}`}
                                      className="shrink-0 cursor-grab touch-none rounded-md p-2 text-[var(--text-secondary)] hover:bg-[var(--bg-layout)] active:cursor-grabbing"
                                    >
                                      <HolderOutlined />
                                    </button>
                                    <ActionButton
                                      htmlType="button"
                                      variant="danger"
                                      size="sm"
                                      icon={<DeleteOutlined />}
                                      aria-label={`Xóa Flow ${index + 1}`}
                                      title={`Xóa Flow ${index + 1}`}
                                      disabled={fields.length === 1}
                                      onClick={() => remove(field.name)}
                                      className="!h-9 !w-9 !p-0"
                                    />
                                  </div>
                                  <FloatingField
                                    name={field.name}
                                    watchName={['joinFlow', 'workflowIds', field.name]}
                                    label={`Flow ${index + 1}`}
                                    type="select"
                                    options={workflowOptions}
                                    required
                                    style={STYLES.DEFAULT}
                                  />
                                </div>
                              )}
                            </SortableJoinedFlow>
                          ))}
                        </div>
                      </DragDropProvider>
                      <ActionButton htmlType="button" variant="secondary" size="sm" disabled={fields.length >= 20} onClick={() => add('')}>
                        Thêm flow
                      </ActionButton>
                    </div>
                  )}
                </Form.List>
              </div>
            )}

            {nodeType === 'start_app' && (
              <div className="flex flex-col gap-4">
                <FloatingField name="packageName" label="Tên gói ứng dụng" required style={STYLES.DEFAULT} />

                <FloatingField name="activityName" label="Tên Activity" style={STYLES.DEFAULT} />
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

                <FloatingField name="by" label="Tìm theo" type="select" options={clickByOptions} required style={STYLES.DEFAULT} />

                <SelectorHelp by={selectedBy} />

                <FloatingField name="value" label="Giá trị" type="textarea" style={STYLES.DEFAULT} />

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

                {formValues?.autoScroll && (
                  <FloatingField
                    name="maxScrollAttempts"
                    label="Số lần cuộn tối đa"
                    type="number"
                    required
                    rules={[{ type: 'number', min: 1, max: 20, message: 'Số lần cuộn phải từ 1 đến 20' }]}
                    style={STYLES.DEFAULT}
                  />
                )}
              </div>
            )}

            {nodeType === 'type_text' && <FloatingField name="text" label="Văn bản" type="textarea" style={STYLES.DEFAULT} />}

            {nodeType === 'swipe' && (
              <div className="flex flex-col gap-4">
                <div className="grid grid-cols-2 gap-3">
                  <FloatingField name="x1" label="X1" type="number" style={STYLES.DEFAULT} />

                  <FloatingField name="y1" label="Y1" type="number" style={STYLES.DEFAULT} />

                  <FloatingField name="x2" label="X2" type="number" style={STYLES.DEFAULT} />

                  <FloatingField name="y2" label="Y2" type="number" style={STYLES.DEFAULT} />
                </div>

                <FloatingField name="duration" label="Thời lượng (mili giây)" type="number" style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'press_key' && <FloatingField name="keyCode" label="Mã phím" type="number" style={STYLES.DEFAULT} />}

            {nodeType === 'shell' && <FloatingField name="command" label="Lệnh Shell" type="textarea" style={STYLES.DEFAULT} />}

            {nodeType === 'api_request' && (
              <div className="flex flex-col gap-4">
                <FloatingField
                  name={['api', 'method']}
                  label="Phương thức"
                  type="select"
                  options={apiMethodOptions}
                  style={STYLES.DEFAULT}
                />

                <FloatingField name={['api', 'url']} label="API URL" style={STYLES.DEFAULT} />

                <div className="rounded-xl border border-[var(--border-default)] bg-white p-3">
                  <div className="mb-3 text-sm font-semibold text-[var(--text-secondary)]">Các tiêu đề yêu cầu</div>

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
                              label="Khóa tiêu đề"
                              style={STYLES.DEFAULT}
                            />

                            <FloatingField
                              name={[field.name, 'value']}
                              watchName={['api', 'headers', field.name, 'value']}
                              label="Giá trị tiêu đề"
                              style={STYLES.DEFAULT}
                            />

                            <button
                              type="button"
                              onClick={() =>
                                confirmDelete({
                                  title: 'Xoá header?',
                                  description: 'Header này sẽ bị xoá khỏi cấu hình request.',
                                  confirmText: 'Xoá header',
                                  onConfirm: () => remove(field.name),
                                })
                              }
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
                          + Thêm tiêu đề
                        </button>
                      </div>
                    )}
                  </Form.List>
                </div>

                <FloatingField name={['api', 'body']} label="Nội dung JSON" type="textarea" style={STYLES.DEFAULT} />

                <FloatingField name={['api', 'saveAs']} label="Lưu thành biến" style={STYLES.DEFAULT} />

                <FloatingField name={['api', 'responsePath']} label="Đường dẫn dữ liệu phản hồi" style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'set_variable' && (
              <div className="flex flex-col gap-4">
                <FloatingField name={['variable', 'variableName']} label="Tên biến" style={STYLES.DEFAULT} />

                <FloatingField name={['variable', 'value']} label="Giá trị" type="textarea" style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'extract_element' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Tìm phần tử như bước Nhấn phần tử, đọc toàn bộ văn bản rồi tự tạo biểu thức chính quy từ dữ liệu mẫu và kết quả mong muốn.
                </div>

                <FloatingField name="by" label="Tìm theo" type="select" options={clickByOptions} required style={STYLES.DEFAULT} />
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
                <FloatingField name="fallbackValue" label="Giá trị fallback khi không tìm thấy" type="textarea" style={STYLES.DEFAULT} />
                <FloatingField name="timeoutSeconds" label="Thời gian chờ tìm phần tử (giây)" type="number" style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'check_invite_code' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Đọc dòng “Mã mời” trên app và so sánh với CODE kiểm tra. Dùng {'{{code}}'} để lấy CODE của flow hoặc Fallback khi flow
                  chưa có CODE.
                </div>
                <FloatingField name="expectedCode" label="CODE kiểm tra" tabFillValue="{{code}}" required style={STYLES.DEFAULT} />
                <FloatingField name="by" label="Tìm theo" type="select" options={clickByOptions} required style={STYLES.DEFAULT} />
                <SelectorHelp by={selectedBy} />
                <FloatingField name="value" label="Giá trị" type="textarea" required style={STYLES.DEFAULT} />
                <FloatingField name="timeoutSeconds" label="Thời gian tìm phần tử (giây)" type="number" style={STYLES.DEFAULT} />
                <FloatingField
                  name="scrollAttempts"
                  label="Số lần cuộn tối đa"
                  type="number"
                  required
                  rules={[{ type: 'number', min: 0, max: 20, message: 'Số lần cuộn phải từ 0 đến 20' }]}
                  style={STYLES.DEFAULT}
                />
              </div>
            )}

            {nodeType === 'get_variable' && getVariableOptions.length > 0 && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Chỉ chọn tác vụ cần chạy. Nhà cung cấp và API key sẽ được BE tự ưu tiên theo cấu hình.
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
                  Tạo ngẫu nhiên văn bản hoặc mật khẩu với độ dài mục tiêu từ 8 đến 12 ký tự và lưu vào biến của luồng. Hệ thống có thể bổ
                  sung số, chữ hoặc chữ kết hợp số ở giữa tên và dãy số hoặc ở cuối. Bước Nhập văn bản có thể dùng {'{{password}}'}.
                </div>

                <FloatingField name={['randomText', 'variableName']} label="Tên biến" style={STYLES.DEFAULT} />

                <FloatingField
                  name={['randomText', 'mode']}
                  label="Chế độ"
                  type="select"
                  options={randomTextModeOptions}
                  style={STYLES.DEFAULT}
                />

                <div className="grid grid-cols-2 gap-3">
                  <FloatingField name={['randomText', 'minYear']} label="Năm nhỏ nhất" type="number" style={STYLES.DEFAULT} />

                  <FloatingField name={['randomText', 'maxYear']} label="Năm lớn nhất" type="number" style={STYLES.DEFAULT} />
                </div>

                <FloatingField
                  name={['randomText', 'numberLength']}
                  label="Độ dài dãy số"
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

            {nodeType === 'repeat_recaptcha' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Chạy flow phụ theo số lượt tối đa. Nếu chọn “Biến có văn bản”, node xóa giá trị cũ trước mỗi lượt và đi tiếp ngay khi biến
                  có nội dung. Hết lượt thì dừng với lỗi.
                </div>
                <FloatingField
                  name={['repeatRecaptcha', 'workflowId']}
                  label="Flow phụ"
                  type="select"
                  options={workflowOptions}
                  required
                  style={STYLES.DEFAULT}
                />
                <FloatingField
                  name={['repeatRecaptcha', 'maxAttempts']}
                  label="Số lượt tối đa"
                  type="number"
                  required
                  rules={[{ type: 'number', min: 1, max: 100 }]}
                  style={STYLES.DEFAULT}
                />
                <FloatingField
                  name={['repeatRecaptcha', 'stopBy']}
                  label="Điều kiện dừng"
                  type="select"
                  options={[{ label: 'Biến có văn bản', value: 'variableNotEmpty' }, ...clickByOptions]}
                  required
                  style={STYLES.DEFAULT}
                />
                <FloatingField
                  name={['repeatRecaptcha', 'stopValue']}
                  label={repeatStopBy === 'variableNotEmpty' ? 'Tên biến văn bản' : 'Giá trị phần tử'}
                  required
                  style={STYLES.DEFAULT}
                />
                <Form.Item name={['repeatRecaptcha', 'pressBackBeforeRetry']} valuePropName="checked">
                  <Checkbox
                    onChange={(event) => {
                      if (!event.target.checked) return
                      form.setFieldValue(['repeatRecaptcha', 'retryClickBy'], undefined)
                      form.setFieldValue(['repeatRecaptcha', 'retryClickValue'], undefined)
                    }}
                  >
                    Bấm phím Back trước lượt tiếp theo
                  </Checkbox>
                </Form.Item>
                <FloatingField
                  name={['repeatRecaptcha', 'delayBetweenAttemptsSeconds']}
                  label="Chờ giữa các lượt (giây)"
                  type="number"
                  rules={[{ type: 'number', min: 0, max: 300 }]}
                  style={STYLES.DEFAULT}
                />
                {!pressBackBeforeRetry && (
                  <>
                    <FloatingField
                      name={['repeatRecaptcha', 'retryClickBy']}
                      label="Nút lùi khi không có kết quả: tìm theo"
                      type="select"
                      options={clickByOptions}
                      style={STYLES.DEFAULT}
                    />
                    {retryClickBy && (
                      <FloatingField
                        name={['repeatRecaptcha', 'retryClickValue']}
                        label="Nút lùi: giá trị"
                        required
                        style={STYLES.DEFAULT}
                      />
                    )}
                  </>
                )}
              </div>
            )}

            {nodeType === 'captcha' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Ghi âm CAPTCHA tiếng Anh từ thiết bị, giải bằng Whisper và lưu văn bản vào biến của luồng.
                  {(restartCycleOnError || stopAllLoopsOnError) && (
                    <>
                      <span className="mt-1 block">Không nhận được text được tính là lỗi.</span>
                      <span className="block">
                        {stopAllLoopsOnError
                          ? 'Dừng toàn bộ luồng vòng lặp, kể cả khi CAPTCHA nằm trong flow Lặp ReCaptcha.'
                          : 'Kết thúc lượt hiện tại và chạy lượt vòng lặp tiếp theo.'}
                      </span>
                    </>
                  )}
                </div>

                <FloatingField name={['captcha', 'variableName']} label="Tên biến" required style={STYLES.DEFAULT} />

                <FloatingField
                  name={['captcha', 'timeLimitSeconds']}
                  label="Thời gian ghi âm (giây)"
                  type="number"
                  rules={[{ type: 'number', min: 1, message: 'Thời gian phải lớn hơn hoặc bằng 1 giây' }]}
                  style={STYLES.DEFAULT}
                />

                <Form.Item name={['captcha', 'playAudioOnComputer']} valuePropName="checked" initialValue={false}>
                  <Checkbox>Phát âm thanh CAPTCHA trên máy tính</Checkbox>
                </Form.Item>
              </div>
            )}

            {nodeType === 'open_web' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Nhập URL dạng https://domain.com/?code={'{{code}}'}. Khi flow chưa có CODE, {'{{code}}'} dùng nội dung trong tab Fallback.
                </div>

                <FloatingField name={['openWeb', 'url']} label="Link URL" required style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'workflow_cycle' && (
              <div className="flex flex-col gap-4">
                <div className="inline-flex items-center gap-2 text-sm font-semibold text-[var(--text-secondary)]">
                  Hướng dẫn vòng lặp
                  <Tooltip title="Mỗi thiết bị tự lấy lượt tiếp theo và chọn luồng theo vị trí trong chu kỳ. Có thể chọn một bước Chốt lượt; nếu bỏ trống hệ thống dùng bước Kết thúc của luồng chính.">
                    <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                  </Tooltip>
                </div>
                <NodeBehaviorOptions nodeType={nodeType} workflowOptions={workflowOptions}>
                  <div className="text-sm font-bold text-[var(--text-primary)]">Thông báo và tiếp tục</div>
                  <FloatingField
                    name={['workflowCycle', 'telegramProgressInterval']}
                    label="Gửi thống kê Telegram mỗi (lượt)"
                    type="number"
                    rules={[{ type: 'number', min: 0, message: 'Nhập 0 để tắt hoặc số lượt lớn hơn 0' }]}
                    style={STYLES.DEFAULT}
                  />
                </NodeBehaviorOptions>
                <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
                  <div>
                    <div className="text-sm font-bold text-[var(--text-primary)]">Nguồn code và lịch lượt</div>
                    <div className="mt-1 text-xs text-[var(--text-tertiary)]">
                      Mã, hạn mức và tên lượt lấy từ trang Cấu hình nhà cung cấp; bước này chỉ chọn cấu hình và gán luồng chạy.
                    </div>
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
                    name={['workflowCycle', 'codeConfigId']}
                    label="Bộ code mặc định"
                    type="select"
                    options={codeConfigOptions}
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
                </section>

                <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
                  <div>
                    <div className="text-sm font-bold">Phân công luồng chạy</div>
                    <div className="mt-1 text-xs text-[var(--text-tertiary)]">Luồng mặc định chạy ở các lượt không có quy tắc riêng.</div>
                  </div>
                  <Form.Item name={['workflowCycle', 'defaultRunType']} label="Loại lượt mặc định" initialValue="reg">
                    <Radio.Group
                      className="grid grid-cols-3 gap-1 text-xs sm:text-sm [&_.ant-radio-wrapper]:!m-0 [&_.ant-radio-wrapper]:whitespace-nowrap"
                      onChange={(event) => {
                        if (event.target.value === 'login' && !form.getFieldValue(['workflowCycle', 'loginAccountType']))
                          form.setFieldValue(['workflowCycle', 'loginAccountType'], 'gmail')
                      }}
                      options={[
                        { label: 'Reg', value: 'reg' },
                        { label: 'No Reg', value: 'no_reg' },
                        { label: 'Login', value: 'login' },
                      ]}
                    />
                  </Form.Item>
                  {defaultRunType === 'login' && (
                    <FloatingField
                      name={['workflowCycle', 'loginAccountType']}
                      label="Loại tài khoản"
                      type="select"
                      options={[
                        { label: 'Gmail', value: 'gmail' },
                        { label: 'Phone', value: 'phone' },
                      ]}
                      required
                      style={STYLES.DEFAULT}
                    />
                  )}
                  <FloatingField
                    name={['workflowCycle', 'defaultWorkflowId']}
                    label="Luồng mặc định"
                    type="select"
                    options={workflowOptions}
                    required
                    style={STYLES.DEFAULT}
                  />
                  {enableChildWorkflowTrigger && (
                    <FloatingField
                      name={['workflowCycle', 'defaultChildWorkflowId']}
                      label="Luồng con mặc định"
                      type="select"
                      options={workflowOptions}
                      required
                      style={STYLES.DEFAULT}
                    />
                  )}
                  <div className="border-t border-[#AAD6FF] pt-4">
                    <div className="text-sm font-bold">Luồng chạy theo tên lượt</div>
                    <div className="mt-1 text-xs text-[var(--text-tertiary)]">Chọn tên lượt từ mẫu rồi gán luồng cần chạy.</div>
                  </div>
                  <Form.List name={['workflowCycle', 'rules']}>
                    {(ruleFields, { add, remove }) => (
                      <div className="flex flex-col gap-3">
                        {ruleFields.map((ruleField, index) => (
                          <div key={ruleField.key} className="flex flex-col gap-3">
                            {index > 0 && <div role="separator" className="mx-1 border-t border-dashed border-[#AAD6FF]" />}
                            <div className="flex flex-col gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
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
                                name={[ruleField.name, 'codeValue']}
                                watchName={['workflowCycle', 'rules', ruleField.name, 'codeValue']}
                                label="Áp dụng cho code"
                                type="select"
                                options={[{ label: 'Tất cả code', value: '__all_codes__' }, ...codeOptions]}
                                style={STYLES.DEFAULT}
                              />
                              <Form.Item name={[ruleField.name, 'runType']} label="Loại lượt" initialValue="reg">
                                <Radio.Group
                                  className="grid grid-cols-3 gap-1 text-xs sm:text-sm [&_.ant-radio-wrapper]:!m-0 [&_.ant-radio-wrapper]:whitespace-nowrap"
                                  onChange={(event) => {
                                    if (
                                      event.target.value === 'login' &&
                                      !form.getFieldValue(['workflowCycle', 'rules', ruleField.name, 'loginAccountType'])
                                    )
                                      form.setFieldValue(['workflowCycle', 'rules', ruleField.name, 'loginAccountType'], 'gmail')
                                  }}
                                  options={[
                                    { label: 'Reg', value: 'reg' },
                                    { label: 'No Reg', value: 'no_reg' },
                                    { label: 'Login', value: 'login' },
                                  ]}
                                />
                              </Form.Item>
                              <Form.Item
                                noStyle
                                shouldUpdate={(previous, current) =>
                                  previous.workflowCycle?.rules?.[ruleField.name]?.runType !==
                                  current.workflowCycle?.rules?.[ruleField.name]?.runType
                                }
                              >
                                {({ getFieldValue }) =>
                                  getFieldValue(['workflowCycle', 'rules', ruleField.name, 'runType']) === 'login' && (
                                    <FloatingField
                                      name={[ruleField.name, 'loginAccountType']}
                                      watchName={['workflowCycle', 'rules', ruleField.name, 'loginAccountType']}
                                      label="Loại tài khoản"
                                      type="select"
                                      options={[
                                        { label: 'Gmail', value: 'gmail' },
                                        { label: 'Phone', value: 'phone' },
                                      ]}
                                      required
                                      style={STYLES.DEFAULT}
                                    />
                                  )
                                }
                              </Form.Item>
                              <FloatingField
                                name={[ruleField.name, 'workflowId']}
                                watchName={['workflowCycle', 'rules', ruleField.name, 'workflowId']}
                                label="Luồng chạy"
                                type="select"
                                options={workflowOptions}
                                required
                                style={STYLES.DEFAULT}
                              />
                              {enableChildWorkflowTrigger && (
                                <FloatingField
                                  name={[ruleField.name, 'childWorkflowId']}
                                  watchName={['workflowCycle', 'rules', ruleField.name, 'childWorkflowId']}
                                  label="Luồng con"
                                  type="select"
                                  options={workflowOptions}
                                  required
                                  style={STYLES.DEFAULT}
                                />
                              )}
                              <ActionButton
                                variant="danger"
                                onClick={() =>
                                  confirmDelete({
                                    title: 'Xoá quy tắc?',
                                    description: 'Quy tắc phân công luồng chạy này sẽ bị xoá.',
                                    confirmText: 'Xoá quy tắc',
                                    onConfirm: () => remove(ruleField.name),
                                  })
                                }
                              >
                                Xóa quy tắc
                              </ActionButton>
                            </div>
                          </div>
                        ))}
                        <ActionButton
                          variant="secondary"
                          disabled={!selectedSchedule}
                          onClick={() =>
                            add({ scheduleGroupId: '', codeValue: '__all_codes__', runType: 'reg', workflowId: '', childWorkflowId: '' })
                          }
                        >
                          + Gán luồng cho tên lượt
                        </ActionButton>
                      </div>
                    )}
                  </Form.List>
                </section>

                <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
                  <div className="inline-flex items-center gap-2">
                    <div className="text-sm font-bold">Luồng kích hoạt theo bước</div>
                    <Tooltip title="Bật để chạy luồng con đã chọn. Đánh dấu một node 'Mốc chạy luồng con' trong flow cha để chạy luồng con tại bước đó; nếu không có mốc, luồng con chạy sau khi flow cha kết thúc. Tắt tùy chọn này để không chạy luồng con.">
                      <QuestionCircleOutlined className="text-[var(--theme-primary)]" />
                    </Tooltip>
                  </div>
                  <Form.Item name={['workflowCycle', 'enableChildWorkflowTrigger']} valuePropName="checked" initialValue={false}>
                    <Checkbox>Kích hoạt luồng con theo bước</Checkbox>
                  </Form.Item>
                  {enableChildWorkflowTrigger && (
                    <div className="flex flex-col gap-3">
                      <FloatingField
                        name={['workflowCycle', 'triggerRule', 'scheduleGroupId']}
                        label="Chỉ áp dụng cho tên lượt"
                        type="select"
                        options={scheduleGroupOptions}
                        required
                        style={STYLES.DEFAULT}
                      />
                    </div>
                  )}
                </section>
                {showLegacyWorkflowCycleConfig && (
                  <div>
                    <Form.List name={['workflowCycle', 'links']}>
                      {(linkFields, { add: addLink, remove: removeLink }) => (
                        <div className="flex flex-col gap-4">
                          {linkFields.map((linkField, linkIndex) => (
                            <section key={linkField.key} className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
                              <div className="text-sm font-bold">Link {linkIndex + 1}</div>
                              <FloatingField
                                name={[linkField.name, 'url']}
                                watchName={['workflowCycle', 'links', linkField.name, 'url']}
                                label="Giá trị link"
                                required
                                style={STYLES.DEFAULT}
                              />
                              <FloatingField
                                name={[linkField.name, 'minTarget']}
                                watchName={['workflowCycle', 'links', linkField.name, 'minTarget']}
                                label="Quota từ"
                                type="number"
                                rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]}
                                style={STYLES.DEFAULT}
                              />
                              <FloatingField
                                name={[linkField.name, 'maxTarget']}
                                watchName={['workflowCycle', 'links', linkField.name, 'maxTarget']}
                                label="Quota đến"
                                type="number"
                                rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]}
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
                                label="Luồng mặc định"
                                type="select"
                                options={workflowOptions}
                                required
                                style={STYLES.DEFAULT}
                              />
                              {enableChildWorkflowTrigger && (
                                <FloatingField
                                  name={[linkField.name, 'defaultChildWorkflowId']}
                                  watchName={['workflowCycle', 'links', linkField.name, 'defaultChildWorkflowId']}
                                  label="Luồng con mặc định"
                                  type="select"
                                  options={workflowOptions}
                                  style={STYLES.DEFAULT}
                                />
                              )}
                              <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                                <div>
                                  <div className="text-xs font-semibold text-[var(--text-secondary)]">Gán luồng cho tên lượt</div>
                                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">
                                    Tên lượt và vị trí lấy từ mẫu đã chọn; luồng vẫn được cấu hình riêng tại bước này.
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
                                            label="Luồng chạy"
                                            type="select"
                                            options={workflowOptions}
                                            required
                                            style={STYLES.DEFAULT}
                                          />
                                          {enableChildWorkflowTrigger && (
                                            <FloatingField
                                              name={[ruleField.name, 'childWorkflowId']}
                                              watchName={[
                                                'workflowCycle',
                                                'links',
                                                linkField.name,
                                                'rules',
                                                ruleField.name,
                                                'childWorkflowId',
                                              ]}
                                              label="Luồng con"
                                              type="select"
                                              options={workflowOptions}
                                              style={STYLES.DEFAULT}
                                            />
                                          )}
                                          <ActionButton
                                            variant="danger"
                                            onClick={() =>
                                              confirmDelete({
                                                title: 'Xoá quy tắc?',
                                                description: 'Quy tắc luồng chạy này sẽ bị xoá.',
                                                confirmText: 'Xoá quy tắc',
                                                onConfirm: () => remove(ruleField.name),
                                              })
                                            }
                                          >
                                            Xóa quy tắc
                                          </ActionButton>
                                        </div>
                                      ))}
                                      <ActionButton
                                        variant="secondary"
                                        onClick={() => add({ positions: '', workflowId: '', childWorkflowId: '' })}
                                      >
                                        + Gán luồng cho tên lượt
                                      </ActionButton>
                                    </div>
                                  )}
                                </Form.List>
                              </div>
                              <div className="flex flex-col gap-4 border-t border-[#AAD6FF] pt-4">
                                <div className="text-xs font-semibold text-[var(--text-secondary)]">
                                  Luồng được gọi sau khi một loại bước chạy thành công
                                </div>
                                <div className="grid gap-3 rounded-xl bg-[var(--bg-layout)] p-3">
                                  <FloatingField
                                    name={[linkField.name, 'triggerRule', 'positions']}
                                    label="Chỉ áp dụng cho các lượt"
                                    style={STYLES.DEFAULT}
                                  />
                                </div>
                              </div>
                              <div className="border-t border-[#AAD6FF] pt-4">
                                <ActionButton
                                  className="w-full"
                                  variant="danger"
                                  onClick={() =>
                                    confirmDelete({
                                      title: 'Xoá code?',
                                      description: `Cấu hình code Link ${linkIndex + 1} sẽ bị xoá.`,
                                      confirmText: 'Xoá code',
                                      onConfirm: () => removeLink(linkField.name),
                                    })
                                  }
                                >
                                  Xóa code
                                </ActionButton>
                              </div>
                            </section>
                          ))}
                          <ActionButton
                            variant="secondary"
                            onClick={() =>
                              addLink({
                                url: '',
                                target: 1,
                                scheduleId: '',
                                cycleLength: 20,
                                defaultWorkflowId: '',
                                defaultChildWorkflowId: '',
                                rules: [],
                                triggerRule: { positions: '' },
                              })
                            }
                          >
                            + Thêm code
                          </ActionButton>
                        </div>
                      )}
                    </Form.List>
                  </div>
                )}

                <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
                  <div className="text-sm font-bold text-[var(--text-primary)]">Thời gian và xử lý lỗi</div>
                  <FloatingField
                    name={['workflowCycle', 'maxConsecutiveErrors']}
                    label="Ngưỡng số lỗi liên tiếp"
                    type="number"
                    required
                    style={STYLES.DEFAULT}
                  />
                  <Form.Item
                    className="!mb-0"
                    name={['workflowCycle', 'autoRestartAfterErrors']}
                    valuePropName="checked"
                    initialValue={false}
                  >
                    <Checkbox>Tự chạy lại sau khi đạt ngưỡng lỗi</Checkbox>
                  </Form.Item>
                  {autoRestartAfterErrors && (
                    <FloatingField
                      name={['workflowCycle', 'errorRestartDelayMinutes']}
                      label="Thời gian chờ chạy lại (phút)"
                      type="number"
                      required
                      rules={[{ type: 'number', min: 0, message: 'Số phút phải lớn hơn hoặc bằng 0' }]}
                      style={STYLES.DEFAULT}
                    />
                  )}
                  <DelayField />
                  <FloatingField
                    name={['workflowCycle', 'delayBetweenCyclesSeconds']}
                    label="Thời gian chạy tiếp theo (giây)"
                    type="number"
                    style={STYLES.DEFAULT}
                  />
                </section>
              </div>
            )}

            {nodeType === 'save_data' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Lưu giá trị của biến vào file tiến độ chung rồi cộng một lượt cho link. Dữ liệu có thể là ID, username, mã tài khoản hoặc
                  bất kỳ giá trị nào lấy từ bước trước.
                </div>
                <FloatingField name={['saveData', 'variableName']} label="Tên biến cần lưu" required style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'install_app' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Nhập tên file trong thư mục APK của Server, ví dụ Bromite.apk. Hệ thống sẽ chờ ADB trả về thành công rồi mới chạy bước
                  tiếp theo.
                </div>

                <FloatingField name={['installApp', 'apkPath']} label="Tên file APK" required style={STYLES.DEFAULT} />
              </div>
            )}

            {nodeType === 'check_apk_download' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Nếu thấy thông báo của file APK đang tải hoặc đã tải xong, workflow tiếp tục. Nếu không thấy, node báo lỗi; bật tùy chọn
                  “Lỗi” để chạy lượt lặp mới.
                </div>
                <FloatingField
                  name={['checkApkDownload', 'fileName']}
                  label="Tên file APK (ví dụ ABC.apk)"
                  required
                  style={STYLES.DEFAULT}
                />
              </div>
            )}

            {nodeType === 'proxy' && (
              <div className="flex flex-col gap-4">
                <FloatingField
                  name={['proxy', 'action']}
                  label="Thao tác proxy"
                  type="select"
                  options={[
                    { label: 'Lấy proxy', value: 'get' },
                    { label: 'Gắn proxy', value: 'set' },
                    { label: 'Lấy và gắn proxy', value: 'get_and_set' },
                  ]}
                  onChange={(action) => {
                    const actionText = form.getFieldValue('actionText')
                    if (actionText === 'Proxy' || actionText === 'Lấy proxy' || actionText === 'Gắn proxy' || actionText === 'Lấy và gắn proxy')
                      form.setFieldValue('actionText', action === 'set' ? 'Gắn proxy' : action === 'get_and_set' ? 'Lấy và gắn proxy' : 'Lấy proxy')
                  }}
                  required
                  style={STYLES.DEFAULT}
                />
                {proxyAction === 'get' && (
                  <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                    Gọi API nhà cung cấp và lưu kết quả vào {'{{proxy}}'}.
                  </div>
                )}
                {proxyAction === 'get_and_set' && (
                  <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                    Lấy proxy từ API, lưu host vào file TXT, kiểm tra trùng nếu bật rồi gắn lên thiết bị. Khi lỗi và bật tự thử lại, node sẽ lấy proxy mới.
                  </div>
                )}
                {proxyAction === 'set' && (
                  <>
                    <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                      Nhập biến như {'{{proxy}}'}, địa chỉ IP:port, hoặc :0 để xoá proxy. Nhấn Tab khi ô trống để điền {'{{proxy}}'}.
                    </div>
                    <FloatingField
                      name={['proxy', 'value']}
                      label="Proxy"
                      tabFillValue="{{proxy}}"
                      required
                      rules={[{ required: true, message: 'Vui lòng nhập proxy, biến hoặc :0' }]}
                      style={STYLES.DEFAULT}
                    />
                  </>
                )}
              </div>
            )}

            {nodeType === 'connect_wifi' && (
              <div className="flex flex-col gap-4">
                <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)]">
                  Node xác nhận đúng SSID. Khi bật kiểm tra Internet, hệ thống kiểm tra trạng thái Android, HTTP thực tế và ping; lỗi liên
                  tiếp đủ ngưỡng sẽ reboot modem. Một lượt thành công sẽ xoá bộ đếm lỗi của thiết bị.
                </div>
                <FloatingField name={['connectWifi', 'ssid']} label="Tên Wi-Fi (SSID)" required style={STYLES.DEFAULT} />
                <FloatingField name={['connectWifi', 'password']} label="Mật khẩu Wi-Fi" required style={STYLES.DEFAULT} />
              </div>
            )}

            {(nodeType === 'start' || nodeType === 'end') && (
              <div className="rounded-xl border border-[var(--border-default)] bg-[var(--bg-layout)] p-4 text-sm leading-6 text-[var(--text-tertiary)]">
                Bước này chỉ cần nội dung hành động, không có cấu hình ADB.
              </div>
            )}

            {nodeType !== 'start' && nodeType !== 'end' && nodeType !== 'workflow_cycle' && <DelayField />}
          </Form>

          {nodeType === 'change_phone' && (
            <div className="mt-4">
              <ChangePhoneConfig value={config.changePhone} onChange={handleChangePhoneConfig} />
            </div>
          )}
        </div>

        {nodeType !== 'start' && (
          <div className="border-t border-[var(--border-default)] p-4">
            <ActionButton
              className="w-full"
              variant="danger"
              onClick={() =>
                confirmDelete({
                  title: 'Xoá bước?',
                  description: (
                    <>
                      Bước <strong>“{selectedNode.data.actionText || selectedNode.data.label}”</strong> và các đường nối liên quan sẽ bị
                      xoá.
                    </>
                  ),
                  confirmText: 'Xoá bước',
                  onConfirm: () => onDeleteNode(selectedNode.id),
                })
              }
            >
              Xoá bước
            </ActionButton>
          </div>
        )}
      </div>
    </>
  )
}
