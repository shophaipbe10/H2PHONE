import { DeleteOutlined, HddOutlined, ReloadOutlined } from '@ant-design/icons'
import { Form, Radio, Tooltip, message } from 'antd'
import { useMemo, useState } from 'react'
import ActionButton from '@/components/ActionButton'
import DeleteConfirmModal from '@/components/DeleteConfirmModal'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import PageSectionHeader from '@/components/PageSectionHeader'
import PageSkeleton from '@/components/PageSkeleton'
import {
  useConnectBoxMutation, useDisconnectBoxMutation, useGetBoxPortsQuery,
  useGetBoxStatusQuery, useGetBoxLogsQuery, useRebootBoxMutation, useRefreshBoxMutation, useSetBoxModeMutation,
  useScanBoxAdbOrderMutation, useGetBoxScanProgressQuery,
  useSetBoxFanSpeedMutation, useSetBoxDefaultModeMutation,
  useClearBoxLogsMutation,
} from '@/services/box.service'
import type { BoxMode } from '@/types/box.type'
import { notiError } from '@/utils/notiError'

const modes: { value: BoxMode; label: string }[] = [
  { value: 1, label: 'USB' }, { value: 2, label: 'OTG' }, { value: 0, label: 'Tắt' },
]
const modeLabel = (mode: number) => modes.find((item) => item.value === mode)?.label ?? 'Chưa rõ'
type ChannelSort = { key: 'box' | 'adb'; direction: 'asc' | 'desc' }

export default function BoxPage() {
  const { data: ports = [], refetch: reloadPorts, isLoading: portsLoading, isFetching: loadingPorts } = useGetBoxPortsQuery()
  const { data: status, isLoading: statusLoading, error: statusError } = useGetBoxStatusQuery()
  const { data: logs = [] } = useGetBoxLogsQuery()
  const [selectedPort, setSelectedPort] = useState<string>()
  const [connect, { isLoading: connecting }] = useConnectBoxMutation()
  const [disconnect, { isLoading: disconnecting }] = useDisconnectBoxMutation()
  const [refresh, { isLoading: refreshing }] = useRefreshBoxMutation()
  const [scanAdbOrder, { isLoading: scanningAdbOrder }] = useScanBoxAdbOrderMutation()
  const { data: scanProgress } = useGetBoxScanProgressQuery(undefined, {
    skip: !scanningAdbOrder,
    pollingInterval: scanningAdbOrder ? 400 : 0,
  })
  const [setMode, { isLoading: changingMode }] = useSetBoxModeMutation()
  const [reboot, { isLoading: rebooting }] = useRebootBoxMutation()
  const [setFanSpeed, { isLoading: changingFan }] = useSetBoxFanSpeedMutation()
  const [setDefaultMode, { isLoading: changingDefault }] = useSetBoxDefaultModeMutation()
  const [clearLogs, { isLoading: clearingLogs }] = useClearBoxLogsMutation()
  const [rebootTarget, setRebootTarget] = useState<number | null | undefined>()
  const [clearLogsOpen, setClearLogsOpen] = useState(false)
  const [channelSort, setChannelSort] = useState<ChannelSort>({ key: 'box', direction: 'asc' })
  const busy = connecting || disconnecting || refreshing || scanningAdbOrder || changingMode || rebooting || changingFan || changingDefault
  const connected = status?.connected ?? false
  const activePort = status?.portName ?? selectedPort ?? ports[0]
  const displayedAdbOrdinals = scanningAdbOrder ? scanProgress?.adbOrdinals : status?.adbOrdinals
  const sortedChannelIndexes = useMemo(() => Array.from({ length: 20 }, (_, index) => index).sort((left, right) => {
    const leftValue = channelSort.key === 'box' ? left + 1 : displayedAdbOrdinals?.[left] ?? null
    const rightValue = channelSort.key === 'box' ? right + 1 : displayedAdbOrdinals?.[right] ?? null
    if (leftValue == null) return rightValue == null ? left - right : 1
    if (rightValue == null) return -1
    const difference = leftValue - rightValue
    return channelSort.direction === 'asc' ? difference : -difference
  }), [channelSort, displayedAdbOrdinals])
  const toggleChannelSort = (key: ChannelSort['key']) => setChannelSort((current) => ({
    key,
    direction: current.key === key && current.direction === 'asc' ? 'desc' : 'asc',
  }))
  const sortIndicator = (key: ChannelSort['key']) => channelSort.key === key
    ? channelSort.direction === 'asc' ? '▲' : '▼'
    : '↕'

  const run = async (action: () => Promise<unknown>, success: string) => {
    try { await action(); message.success(success); return true }
    catch (error) { notiError(error, 'Không thể điều khiển BOX P30'); return false }
  }
  const changeMode = (channel: number | null, mode: BoxMode) => {
    void run(() => setMode({ channel, mode }).unwrap(), channel == null
      ? `Đã chuyển tất cả cổng sang ${modeLabel(mode)}`
      : `Đã chuyển cổng ${String(channel).padStart(2, '0')} sang ${modeLabel(mode)}`)
  }

  return <div className="flex w-full min-w-0 flex-col gap-4 pb-6">
    <PageSectionHeader icon={<HddOutlined />} title="Quản lý BOX P30"
      description="Điều khiển 20 cổng qua COM: USB, OTG, Tắt và Khởi động lại." />

    {portsLoading && statusLoading ? <PageSkeleton /> :
      <div className="grid min-w-0 grid-cols-1 items-stretch gap-4 lg:grid-cols-[minmax(275px,310px)_minmax(0,1fr)]">
        <aside className="flex min-w-0 flex-col gap-4">
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex items-center justify-between gap-3">
              <h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Cổng kết nối</h3>
              <Badge tone={connected ? 'success' : 'default'} className="!px-2.5 !py-1.5">{connected ? 'Đã kết nối' : 'Chưa kết nối'}</Badge>
            </div>
            <Form className="[&_.ant-form-item]:!mb-0">
              <FloatingField name="serialPort" label="Serial Port" type="select" style={STYLES.DEFAULT}
                value={activePort} options={ports.map((port) => ({ value: port, label: port }))}
                disabled={connected || busy} onChange={setSelectedPort}
                config={{ loading: loadingPorts, allowClear: false, select: { showSearch: true } }} />
            </Form>
            <div className="grid grid-cols-2 gap-3">
              <ActionButton variant="secondary" className="w-full" disabled={busy} loading={loadingPorts}
                onClick={() => void reloadPorts()}>Quét cổng</ActionButton>
              {connected ?
                <ActionButton variant="danger" className="w-full" disabled={busy} loading={disconnecting}
                  onClick={() => void run(() => disconnect().unwrap(), 'Đã ngắt kết nối BOX P30')}>Ngắt kết nối</ActionButton>
                : <ActionButton className="w-full" disabled={!activePort || busy} loading={connecting}
                    onClick={() => activePort && void run(() => connect(activePort).unwrap(), 'Đã kết nối BOX P30')}>Kết nối</ActionButton>}
            </div>
            {connected && <ActionButton variant="secondary" icon={<ReloadOutlined />} className="w-full" disabled={busy}
              loading={refreshing} onClick={() => void run(() => refresh().unwrap(), 'Đã cập nhật trạng thái BOX P30')}>
              Làm mới trạng thái
            </ActionButton>}
            {statusError && <p className="m-0 text-sm text-red-600">Không đọc được trạng thái BOX. Kiểm tra COM rồi thử lại.</p>}
          </section>

          <section className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Trạng thái BOX</h3>
            <div className="grid grid-cols-2 gap-3">
              <div className="rounded-xl bg-blue-50 p-3"><div className="text-xs text-[var(--text-tertiary)]">Nhiệt độ BOX</div>
                <strong className="mt-1 block text-xl text-[var(--text-primary)]">{status?.temperature == null ? '—' : `${status.temperature.toFixed(1)} °C`}</strong></div>
              <div className="rounded-xl bg-cyan-50 p-3"><div className="text-xs text-[var(--text-tertiary)]">Điện áp</div>
                <strong className="mt-1 block text-xl text-[var(--text-primary)]">{status?.voltage == null ? '—' : `${status.voltage.toFixed(2)} V`}</strong></div>
            </div>
            <div className="grid grid-cols-2 gap-2">
              <Badge tone="cyan" className="justify-center !px-2 !py-2">{status?.boardPresent?.filter(Boolean).length ?? 0} bo mạch</Badge>
              {modes.map(({ value, label }) => <Badge key={value} className="justify-center !px-2 !py-2" tone={value === 1 ? 'success' : value === 2 ? 'blue' : 'default'}>
                {label}: {status?.channels.filter((mode) => mode === value).length ?? 0}
              </Badge>)}
            </div>
          </section>

          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div><h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Cấu hình mặc định</h3>
              <p className="m-0 mt-1 text-sm text-[var(--text-tertiary)]">Áp dụng cho BOX khi khởi động.</p></div>
            <div className="flex flex-col gap-2"><span className="text-sm font-medium">Tốc độ quạt</span>
              <Radio.Group value={status?.fanSpeed ?? undefined} disabled={!connected || busy}
                onChange={(event) => void run(() => setFanSpeed(event.target.value as number).unwrap(), 'Đã cập nhật tốc độ quạt')}
                className="flex flex-wrap gap-x-3 gap-y-2">
                <Radio value={1}>Nhỏ</Radio><Radio value={2}>Vừa</Radio><Radio value={3}>Lớn</Radio>
              </Radio.Group>
            </div>
            <div className="flex flex-col gap-2 border-t border-slate-100 pt-3"><span className="text-sm font-medium">Chế độ khởi động</span>
              <Radio.Group value={status?.defaultMode ?? undefined} disabled={!connected || busy}
                onChange={(event) => void run(() => setDefaultMode(event.target.value as BoxMode).unwrap(), 'Đã cập nhật chế độ khởi động')}
                className="flex flex-wrap gap-x-3 gap-y-2">
                {modes.map(({ value, label }) => <Radio key={value} value={value}>{label}</Radio>)}
              </Radio.Group>
            </div>
          </section>

          <section className="flex min-h-64 min-w-0 flex-1 flex-col gap-1 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex flex-wrap items-center justify-between gap-2"><h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Nhật ký BOX</h3>
              <div className="flex items-center gap-2"><Badge tone="blue">{logs.length} sự kiện</Badge>
                <Tooltip title="Xóa nhật ký">
                  <span><ActionButton size="sm" variant="danger" icon={<DeleteOutlined />} className="!w-8 !p-0"
                    style={{ background: '#FEF2F2', color: '#DC2626', border: '1px solid #FECACA', boxShadow: 'none' }}
                    aria-label="Xóa nhật ký" disabled={logs.length === 0 || clearingLogs} loading={clearingLogs}
                    onClick={() => setClearLogsOpen(true)} /></span>
                </Tooltip>
              </div></div>
            <div className="min-h-0 flex-1 overflow-y-auto rounded-xl bg-slate-50 px-3 pb-3 pt-1" aria-live="polite">
              {logs.length === 0 ? <p className="m-0 text-sm text-[var(--text-tertiary)]">Chưa có thao tác nào. Kết nối BOX để bắt đầu.</p> :
                [...logs].reverse().map((log, index) => <div key={`${log.time}-${index}`} className="flex flex-col gap-1 border-b border-slate-200 py-1.5 text-sm last:border-b-0">
                  <time className="text-xs text-[var(--text-tertiary)]">{new Date(log.time).toLocaleTimeString('vi-VN')}</time>
                  <span className={log.level === 'error' ? 'break-words text-red-600' : 'break-words text-[var(--text-primary)]'}>{log.message}</span>
                </div>)}
            </div>
          </section>
        </aside>

        <div className="flex min-w-0 flex-col gap-4">
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Hành động cho nhiều máy</h3>
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              {modes.map(({ value, label }) => <ActionButton key={value} variant={value === 0 ? 'danger' : value === 2 ? 'secondary' : 'primary'}
                className="w-full" disabled={!connected || busy} onClick={() => changeMode(null, value)}>Tất cả {label}</ActionButton>)}
              <ActionButton variant="warning" className="w-full" disabled={!connected || busy}
                onClick={() => setRebootTarget(null)}>Khởi động lại</ActionButton>
            </div>
          </section>

          <section className="flex min-w-0 flex-col gap-3">
            <div className="flex flex-wrap items-end justify-between gap-3">
              <div><h3 className="m-0 text-base font-semibold text-[var(--text-primary)]">Chức năng từng cổng</h3>
                <p className="m-0 mt-1 text-sm text-[var(--text-tertiary)]">Chọn chế độ hoặc khởi động lại riêng từng cổng.</p></div>
              <div className="flex flex-wrap items-center justify-end gap-3">
                <div className="flex items-center gap-2 text-sm text-[var(--text-tertiary)]"><span className="h-3 w-3 rounded bg-cyan-100 ring-1 ring-cyan-300" /> STT nền xanh: có bo mạch</div>
                <ActionButton size="sm" variant="secondary" loading={scanningAdbOrder} disabled={!connected || busy}
                  onClick={() => void run(() => scanAdbOrder().unwrap(), 'Đã dò xong STT ADB')}>
                  {scanningAdbOrder ? `Đang dò ${scanProgress?.percent ?? 0}%` : 'Dò STT ADB'}
                </ActionButton>
              </div>
            </div>
            <div className="min-w-0 overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div className="hidden grid-cols-[3.5rem_5rem_minmax(0,1fr)_8.5rem] items-center gap-3 border-b border-[#AAD6FF] bg-blue-50 px-4 py-3 text-sm font-semibold text-[var(--text-primary)] sm:grid">
                <button type="button" className="text-center font-semibold" onClick={() => toggleChannelSort('box')}>STT {sortIndicator('box')}</button>
                <button type="button" className="text-center font-semibold" onClick={() => toggleChannelSort('adb')}>STT ADB {sortIndicator('adb')}</button>
                <span className="text-center">Chức năng</span><span className="text-center">Thao tác</span>
              </div>
              {sortedChannelIndexes.map((index) => {
                const channel = index + 1
                const currentMode = status?.channels[index] ?? -1
                const hasBoard = status?.boardPresent?.[index] ?? false
                const adbOrdinal = displayedAdbOrdinals?.[index] ?? null
                return <div key={channel} className="flex flex-col gap-3 border-b border-slate-100 px-4 py-3 last:border-b-0 hover:bg-blue-50/50 sm:grid sm:grid-cols-[3.5rem_5rem_minmax(0,1fr)_8.5rem] sm:items-center sm:gap-3 sm:py-2">
                  <div className={`-mx-4 -mt-3 flex items-center justify-between gap-3 px-4 py-3 sm:-my-2 sm:-ml-4 sm:mr-0 sm:h-full sm:justify-center sm:border-r sm:border-slate-100 sm:px-2 sm:py-2 ${connected && hasBoard ? 'bg-cyan-100' : ''}`}
                    title={connected ? (hasBoard ? 'Có bo mạch cắm vào' : 'Chưa phát hiện bo mạch') : 'Chưa kết nối'}>
                    <span className="font-semibold text-[var(--text-primary)]">{String(channel).padStart(2, '0')}</span>
                    <Badge tone={hasBoard ? 'cyan' : 'default'} className="sm:hidden">{connected ? (hasBoard ? 'Có bo mạch' : 'Trống') : 'Chưa rõ'}</Badge>
                  </div>
                  <div className="flex items-center justify-between gap-3 sm:justify-center">
                    <span className="text-sm text-[var(--text-tertiary)] sm:hidden">STT ADB</span>
                    <span className="font-semibold text-[var(--text-primary)]">{adbOrdinal == null ? '—' : String(adbOrdinal).padStart(2, '0')}</span>
                  </div>
                  <Radio.Group value={connected && currentMode >= 0 ? currentMode : undefined} disabled={!connected || busy}
                    onChange={(event) => changeMode(channel, event.target.value as BoxMode)}
                    className="box-channel-modes flex flex-wrap justify-start gap-x-4 gap-y-2 sm:justify-center [&_.ant-radio-wrapper]:!mr-0" aria-label={`Chế độ cổng ${String(channel).padStart(2, '0')}`}>
                    {modes.map(({ value, label }) => <Radio key={value} value={value}>{label}</Radio>)}
                  </Radio.Group>
                  <Tooltip title={`Khởi động lại cổng ${String(channel).padStart(2, '0')}`}>
                    <span className="mx-auto"><ActionButton size="sm" variant="warning" icon={<ReloadOutlined />} className="!w-9 !p-0"
                      style={{ background: '#FFF7E6', color: '#9A5800', border: '1px solid #F3CC7A', boxShadow: 'none' }}
                      disabled={!connected || busy || currentMode === 0}
                      aria-label={`Khởi động lại cổng ${String(channel).padStart(2, '0')}`}
                      onClick={() => setRebootTarget(channel)} /></span>
                  </Tooltip>
                </div>
              })}
            </div>
          </section>
        </div>
      </div>}

    <DeleteConfirmModal action="reboot" open={rebootTarget !== undefined} title="Xác nhận khởi động lại"
      confirmText="Khởi động lại" loading={rebooting}
      onCancel={() => setRebootTarget(undefined)} onConfirm={() => {
        const channel = rebootTarget ?? null
        void run(() => reboot({ channel }).unwrap(), channel == null ? 'Đã khởi động lại tất cả cổng'
          : `Đã khởi động lại cổng ${String(channel).padStart(2, '0')}`)
          .then((succeeded) => { if (succeeded) setRebootTarget(undefined) })
      }} description={rebootTarget == null ? 'Khởi động lại tất cả cổng đang bật?' : `Khởi động lại cổng ${String(rebootTarget).padStart(2, '0')}?`} />
    <DeleteConfirmModal open={clearLogsOpen} title="Xóa nhật ký BOX?" description="Toàn bộ nhật ký BOX sẽ bị xóa."
      confirmText="Xóa nhật ký" loading={clearingLogs} onCancel={() => setClearLogsOpen(false)}
      onConfirm={() => { void run(() => clearLogs().unwrap(), 'Đã xóa nhật ký BOX').then((succeeded) => { if (succeeded) setClearLogsOpen(false) }) }} />
  </div>
}
