import { ROUTES } from '@/constants/routes'
import { IMAGES } from '@/constants/IMAGES'
import {
  AppstoreOutlined,
  BarChartOutlined,
  CodeOutlined,
  HddOutlined,
  PlayCircleOutlined,
  ReloadOutlined,
  SettingOutlined,
} from '@ant-design/icons'
import { Drawer, Image, Layout, Menu, Switch, Tooltip, message } from 'antd'
import { useState } from 'react'
import ModemRebootConfirmModal from '@/components/ModemRebootConfirmModal'
import { MdOutlinePhoneIphone } from 'react-icons/md'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { HUBS } from '@/constants/hubs'
import { useSignalRStatus, type RealtimeStatus } from '@/hooks/useSignalRStatus'
import { useDeviceMirrorWebSocketStatus } from '@/hooks/useDeviceMirrorWebSocketStatus'
import { useGetProviderBalancesQuery } from '@/services/providerConfig.service'
import Badge, { type BadgeTone } from '@/components/Badge'
import ActionButton from '@/components/ActionButton'
import ProviderBalanceCard from './_components/ProviderBalanceCard'
import {
  useGetModemAutoRebootQuery,
  useRebootModemMutation,
  useOpenAdbCmdMutation,
  useGetRegPhoneQuery,
  useGetRegPhoneRunNowQuery,
  useSetModemAutoRebootMutation,
  useSetRegPhoneMutation,
  useSetRegPhoneRunNowMutation,
} from '@/services/options.service'
import { notiError } from '@/utils/notiError'

const { Sider: AntSider } = Layout

type SystemConnectionStatus = RealtimeStatus | 'idle'

const connectionStatusMeta: Record<SystemConnectionStatus, { label: string; tone: BadgeTone; dotClassName: string }> = {
  online: { label: 'Trực tuyến', tone: 'success', dotClassName: 'bg-emerald-500' },
  connecting: {
    label: 'Đang kết nối',
    tone: 'warning',
    dotClassName: 'animate-pulse bg-amber-500',
  },
  offline: { label: 'Ngoại tuyến', tone: 'error', dotClassName: 'bg-red-500' },
  idle: { label: 'Chưa hoạt động', tone: 'default', dotClassName: 'bg-slate-400' },
}

const menuItems = [
  {
    key: ROUTES.DEVICE_MIRROR,
    icon: <MdOutlinePhoneIphone />,
    label: <Link to={ROUTES.DEVICE_MIRROR}>Màn hình</Link>,
  },
  {
    key: ROUTES.DEVICES,
    icon: <AppstoreOutlined />,
    label: <Link to={ROUTES.DEVICES}>Thiết bị</Link>,
  },
  {
    key: ROUTES.STATISTICS,
    icon: <BarChartOutlined />,
    label: <Link to={ROUTES.STATISTICS}>Thống kê</Link>,
  },
  {
    key: ROUTES.WORKFLOW,
    icon: <PlayCircleOutlined />,
    label: <Link to={ROUTES.WORKFLOW}>Luồng chạy</Link>,
  },
  {
    key: ROUTES.PROVIDER_CONFIG,
    icon: <SettingOutlined />,
    label: <Link to={ROUTES.PROVIDER_CONFIG}>Cấu hình</Link>,
  },
  {
    key: ROUTES.BOX,
    icon: <HddOutlined />,
    label: <Link to={ROUTES.BOX}>BOX P30</Link>,
  },
]

type SidebarProps = {
  collapsed: boolean
  mobileOpen: boolean
  onMobileClose: () => void
}

const PROVIDER_BALANCE_POLLING_INTERVAL_MS = 5 * 60 * 1000

export default function Sidebar({ collapsed, mobileOpen, onMobileClose }: SidebarProps) {
  const location = useLocation()
  const navigate = useNavigate()
  const realtimeStatus = useSignalRStatus(HUBS.devices)
  const mirrorWebSocketStatus = useDeviceMirrorWebSocketStatus()
  const [rebootModem, { isLoading: modemRebooting }] = useRebootModemMutation()
  const [openAdbCmd, { isLoading: openingAdbCmd }] = useOpenAdbCmdMutation()
  const { data: modemAutoReboot, isLoading: modemAutoRebootLoading } = useGetModemAutoRebootQuery()
  const [setModemAutoReboot, { isLoading: modemAutoRebootUpdating }] = useSetModemAutoRebootMutation()
  const [rebootConfirmOpen, setRebootConfirmOpen] = useState(false)

  const confirmReboot = async () => {
    try {
      const result = await rebootModem().unwrap()
      if (result.status !== 'Success') throw new Error(result.message)
      setRebootConfirmOpen(false)
      message.success(result.message)
    } catch (error) {
      notiError(error, 'Không thể reboot modem')
    }
  }
  const { data: regPhone, isLoading: regPhoneLoading } = useGetRegPhoneQuery()
  const [setRegPhone, { isLoading: regPhoneUpdating }] = useSetRegPhoneMutation()
  const { data: regPhoneRunNow, isLoading: regPhoneRunNowLoading } = useGetRegPhoneRunNowQuery(undefined, { pollingInterval: 2000 })
  const [setRegPhoneRunNow, { isLoading: regPhoneRunNowUpdating }] = useSetRegPhoneRunNowMutation()
  const signalRStatusMeta = connectionStatusMeta[realtimeStatus]
  const mirrorStatusMeta = {
    ...connectionStatusMeta[mirrorWebSocketStatus.status],
    ...(mirrorWebSocketStatus.activeConnections > 0 && {
      label: `${mirrorWebSocketStatus.onlineConnections}/${mirrorWebSocketStatus.activeConnections} trực tuyến`,
    }),
  }
  const {
    data: providerBalances = [],
    isLoading: providerBalancesLoading,
    isFetching: providerBalancesFetching,
    refetch: refetchProviderBalances,
  } = useGetProviderBalancesQuery(undefined, { pollingInterval: PROVIDER_BALANCE_POLLING_INTERVAL_MS })

  const selectedKey = menuItems.find((item) => location.pathname.startsWith(item.key))?.key || ROUTES.DEVICE_MIRROR

  const sidebarContent = (isCollapsed: boolean, onNavigate?: () => void) => (
    <div className="flex h-full flex-col">
      <div
        className={[
          'flex h-16 items-center border-b border-[var(--border-default)] px-4',
          isCollapsed ? 'justify-center !px-0' : 'gap-3',
        ].join(' ')}
      >
        <Image preview={false} src={IMAGES.logo} alt="H2 PHONE" height={60} width={60} className=" shrink-0 rounded-xl object-cover " />
        {!isCollapsed && (
          <div className="min-w-0">
            <div className="truncate text-base font-bold text-[var(--text-primary)]">H2 PHONE</div>
            <div className="truncate text-xs text-[var(--text-tertiary)]">Bảng điều khiển thiết bị</div>
          </div>
        )}
      </div>
      <div className={`flex min-h-0 flex-1 flex-col overflow-y-auto ${isCollapsed ? 'px-2 py-4' : 'px-3 py-4'}`}>
        {!isCollapsed && (
          <div className="mb-4 cursor-default rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-3">
            <div className="mb-2 text-xs font-medium text-[var(--text-tertiary)]">Trạng thái hệ thống</div>
            <div className="flex flex-col gap-2">
              <SystemStatusRow label="Device" meta={mirrorStatusMeta} />
              <SystemStatusRow label="Notify" meta={signalRStatusMeta} />
              <div className="flex items-center justify-between gap-3">
                <Tooltip title="Tắt để node Wi-Fi vẫn báo lỗi nhưng không tự reboot modem.">
                  <span className="text-sm font-semibold text-[var(--text-primary)]">Auto Reboot</span>
                </Tooltip>
                <Switch
                  size="small"
                  aria-label="Bật hoặc tắt tự reboot modem khi workflow gặp lỗi Wi-Fi"
                  checked={modemAutoReboot?.enabled ?? true}
                  loading={modemAutoRebootLoading || modemAutoRebootUpdating}
                  onChange={(enabled) => {
                    void setModemAutoReboot(enabled)
                      .unwrap()
                      .catch((error) => notiError(error, 'Không thể cập nhật tự reboot modem'))
                  }}
                />
              </div>
              <div className="flex items-center justify-between gap-3">
                <span className="text-sm font-semibold text-[var(--text-primary)]">Reboot WF</span>
                <Tooltip title="Reboot modem WF ngay">
                  <button
                    type="button"
                    aria-label="Reboot modem WF ngay"
                    disabled={modemRebooting}
                    className="flex h-7 w-7 items-center justify-center text-blue-700 transition-transform duration-500 enabled:hover:rotate-180 disabled:opacity-50"
                    onClick={() => setRebootConfirmOpen(true)}
                  >
                    <ReloadOutlined spin={modemRebooting} />
                  </button>
                </Tooltip>
              </div>
              <div className="flex items-center justify-between gap-3">
                <Tooltip title="Tắt để vòng lặp dùng luồng mặc định thay vì luồng được gán theo tên lượt. Có hiệu lực từ lượt kế tiếp.">
                  <span className="text-sm font-semibold text-[var(--text-primary)]">Reg Phone</span>
                </Tooltip>
                <Switch
                  size="small"
                  aria-label="Bật hoặc tắt chạy luồng theo tên lượt"
                  checked={regPhone?.enabled ?? false}
                  loading={regPhoneLoading || regPhoneUpdating}
                  onChange={(enabled) => {
                    void setRegPhone(enabled)
                      .unwrap()
                      .catch((error) => notiError(error, 'Không thể cập nhật Reg Phone'))
                  }}
                />
              </div>
              {regPhone?.enabled && (
                <div className="flex items-center justify-between gap-3">
                  <Tooltip title="Một thiết bị đang chạy có cấu hình theo tên lượt sẽ nhận yêu cầu ở lượt kế tiếp, rồi công tắc tự tắt.">
                    <span className="text-sm font-semibold text-[var(--text-primary)]">Chạy ngay</span>
                  </Tooltip>
                  <Switch
                    size="small"
                    checked={regPhoneRunNow?.enabled ?? false}
                    loading={regPhoneRunNowLoading || regPhoneRunNowUpdating}
                    onChange={(enabled) =>
                      void setRegPhoneRunNow(enabled)
                        .unwrap()
                        .catch((error) => notiError(error, 'Không thể cập nhật Chạy ngay'))
                    }
                  />
                </div>
              )}
            </div>
          </div>
        )}
        {!isCollapsed && (
          <ActionButton
            variant="secondary"
            size="sm"
            icon={<CodeOutlined />}
            loading={openingAdbCmd}
            className="mb-4 w-full"
            onClick={() => {
              void openAdbCmd()
                .unwrap()
                .then(() => message.success('Đã mở CMD tại thư mục ADB'))
                .catch((error) => notiError(error, 'Không thể mở CMD'))
            }}
          >
            Mở CMD
          </ActionButton>
        )}
        <Menu
          mode="inline"
          inlineCollapsed={isCollapsed}
          selectedKeys={[selectedKey]}
          items={menuItems}
          onClick={({ key }) => {
            navigate(key)
            onNavigate?.()
          }}
          className="custom-sidebar-menu !border-none !bg-transparent"
        />
        {!isCollapsed && (
          <ProviderBalanceCard
            balances={providerBalances}
            loading={providerBalancesLoading}
            refreshing={providerBalancesFetching && !providerBalancesLoading}
            pollingIntervalMs={PROVIDER_BALANCE_POLLING_INTERVAL_MS}
            onRefresh={() => refetchProviderBalances()}
          />
        )}
      </div>
    </div>
  )

  return (
    <>
      <ModemRebootConfirmModal
        open={rebootConfirmOpen}
        loading={modemRebooting}
        onCancel={() => setRebootConfirmOpen(false)}
        onConfirm={() => void confirmReboot()}
      />
      <AntSider
        width={260}
        collapsedWidth={76}
        collapsed={collapsed}
        trigger={null}
        className="!fixed !left-0 !top-0 z-20 !hidden h-screen overflow-hidden border-r border-[var(--border-default)] !bg-[var(--bg-sidebar)] lg:!block"
      >
        {sidebarContent(collapsed)}
      </AntSider>
      <Drawer
        rootClassName="mobile-sidebar-drawer"
        open={mobileOpen}
        onClose={onMobileClose}
        placement="left"
        width={280}
        closable={false}
        styles={{ body: { padding: 0, background: 'var(--bg-sidebar)' } }}
      >
        {sidebarContent(false, onMobileClose)}
      </Drawer>
    </>
  )
}

function SystemStatusRow({ label, meta }: { label: string; meta: { label: string; tone: BadgeTone; dotClassName: string } }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="text-sm font-semibold text-[var(--text-primary)]">{label}</span>
      <Badge tone={meta.tone} className="gap-1.5 !px-3 !py-1.5">
        <span className={`h-1.5 w-1.5 rounded-full ${meta.dotClassName}`} />
        {meta.label}
      </Badge>
    </div>
  )
}
