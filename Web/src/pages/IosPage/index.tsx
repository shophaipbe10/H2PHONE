import { AppleOutlined, ReloadOutlined } from '@ant-design/icons'
import { Form, Radio, message } from 'antd'
import { useState } from 'react'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import PageSectionHeader from '@/components/PageSectionHeader'
import {
  useCallIosMutation,
  useConnectIosMutation,
  useDisconnectIosMutation,
  useGetIosConnectionsQuery,
  useGetIosUsbDevicesQuery,
} from '@/services/ios.service'
import type { ConnectIosPayload } from '@/types/ios.type'
import { notiError } from '@/utils/notiError'

export default function IosPage() {
  const [form] = Form.useForm<ConnectIosPayload>()
  const transport = Form.useWatch('transport', form) ?? 'usb'
  const { data: usbDevices = [], isFetching: scanning, refetch: scanUsb } = useGetIosUsbDevicesQuery()
  const { data: connections = [] } = useGetIosConnectionsQuery(undefined, { pollingInterval: 5000 })
  const [connect, { isLoading: connecting }] = useConnectIosMutation()
  const [disconnect, { isLoading: disconnecting }] = useDisconnectIosMutation()
  const [call, { isLoading: calling }] = useCallIosMutation()
  const [lastResult, setLastResult] = useState('')

  const submit = async () => {
    try {
      const values = await form.validateFields()
      await connect({ ...values, port: values.port ? Number(values.port) : undefined }).unwrap()
      message.success('Đã kết nối iPhone')
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return
      notiError(error, 'Không thể kết nối iPhone')
    }
  }

  const inspect = async (id: string) => {
    try {
      const result = await call({ id, method: 'device.info' }).unwrap()
      setLastResult(JSON.stringify(result, null, 2))
    } catch (error) { notiError(error, 'Không đọc được thông tin iPhone') }
  }

  return <div className="flex w-full min-w-0 flex-col gap-4 pb-6">
    <PageSectionHeader icon={<AppleOutlined />} title="Điều khiển iOS"
      description="Kết nối iPhone jailbreak qua USB hoặc Wi-Fi trong cùng mạng LAN." />
    <div className="grid min-w-0 grid-cols-1 gap-4 lg:grid-cols-[minmax(280px,380px)_minmax(0,1fr)]">
      <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <div><h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Kết nối mới</h3>
          <p className="m-0 mt-1 text-sm text-[var(--text-tertiary)]">Mã ghép đôi hiển thị trong H2PHONE trên iPhone.</p></div>
        <Form form={form} initialValues={{ transport: 'usb', port: 29482 }} className="flex flex-col gap-4 [&_.ant-form-item]:!mb-0">
          <Form.Item name="transport"><Radio.Group buttonStyle="solid" className="grid w-full grid-cols-2">
            <Radio.Button className="text-center" value="usb">USB</Radio.Button>
            <Radio.Button className="text-center" value="wifi">Wi-Fi</Radio.Button>
          </Radio.Group></Form.Item>
          {transport === 'usb' ? <>
            <FloatingField name="udid" watchName="udid" label="iPhone USB" type="select" required style={STYLES.DEFAULT}
              options={usbDevices.map(({ udid }) => ({ value: udid, label: udid }))}
              config={{ loading: scanning, select: { showSearch: true } }} />
            <ActionButton variant="secondary" icon={<ReloadOutlined />} loading={scanning} onClick={() => void scanUsb()}>Quét lại USB</ActionButton>
          </> : <div className="grid grid-cols-1 gap-4 sm:grid-cols-[minmax(0,1fr)_110px]">
            <FloatingField name="address" watchName="address" label="IP LAN của iPhone" required style={STYLES.DEFAULT} />
            <FloatingField name="port" watchName="port" label="Port" type="number" required style={STYLES.DEFAULT}
              config={{ number: { min: 1, max: 65535 } }} />
          </div>}
          <FloatingField name="pairingCode" watchName="pairingCode" label="Mã ghép đôi" required style={STYLES.DEFAULT} />
          <ActionButton className="w-full" loading={connecting} onClick={() => void submit()}>Kết nối iPhone</ActionButton>
        </Form>
      </section>
      <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <div className="flex flex-wrap items-center justify-between gap-3"><h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Thiết bị đã kết nối</h3>
          <Badge tone={connections.length ? 'success' : 'default'}>{connections.length} thiết bị</Badge></div>
        {connections.length === 0 ? <p className="m-0 text-sm text-[var(--text-tertiary)]">Chưa có iPhone nào được kết nối.</p> :
          <div className="grid grid-cols-1 gap-3 xl:grid-cols-2">{connections.map((connection) =>
            <article key={connection.id} className="flex min-w-0 flex-col gap-3 rounded-xl border border-[#AAD6FF] bg-blue-50/40 p-3">
              <div className="flex min-w-0 items-start justify-between gap-3"><div className="min-w-0"><strong className="block truncate text-[var(--text-primary)]">{connection.deviceName}</strong>
                <span className="block break-all text-xs text-[var(--text-tertiary)]">{connection.udid ?? connection.endpoint}</span></div>
                <Badge tone="blue">{connection.transport.toUpperCase()}</Badge></div>
              <div className="grid grid-cols-2 gap-2"><ActionButton size="sm" variant="secondary" loading={calling} onClick={() => void inspect(connection.id)}>Thông tin</ActionButton>
                <ActionButton size="sm" variant="danger" loading={disconnecting} onClick={() => void disconnect(connection.id).unwrap().catch((error) => notiError(error, 'Không thể ngắt iPhone'))}>Ngắt</ActionButton></div>
            </article>)}</div>}
        {lastResult && <pre className="m-0 max-h-72 overflow-auto whitespace-pre-wrap break-all rounded-xl bg-slate-50 p-3 text-xs text-[var(--text-primary)]">{lastResult}</pre>}
      </section>
    </div>
  </div>
}
