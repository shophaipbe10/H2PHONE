import { ROUTES } from '@/constants/routes'
import { IMAGES } from '@/constants/IMAGES'
import {
  AppstoreOutlined,
  BarChartOutlined,
  CloudServerOutlined,
  PlayCircleOutlined,
  SettingOutlined,
} from '@ant-design/icons'
import { Drawer, Image, Layout, Menu } from 'antd'
import { MdOutlinePhoneIphone } from 'react-icons/md'
import { Link, useLocation } from 'react-router-dom'
import { HUBS } from '@/constants/hubs'
import { useSignalRStatus, type RealtimeStatus } from '@/hooks/useSignalRStatus'
import { useGetProviderBalancesQuery } from '@/services/providerConfig.service'
import ProviderBalanceCard from './_components/ProviderBalanceCard'

const { Sider: AntSider } = Layout

const realtimeStatusMeta: Record<RealtimeStatus, { label: string; className: string; dotClassName: string }> = {
  online: { label: 'Trực tuyến', className: 'border-emerald-400 bg-emerald-50 text-emerald-700', dotClassName: 'bg-emerald-500' },
  connecting: {
    label: 'Đang kết nối',
    className: 'border-amber-400 bg-amber-50 text-amber-700',
    dotClassName: 'animate-pulse bg-amber-500',
  },
  offline: { label: 'Ngoại tuyến', className: 'border-red-400 bg-red-50 text-red-700', dotClassName: 'bg-red-500' },
}

const menuItems = [
  {
    key: ROUTES.DEVICE_MIRROR,
    icon: <MdOutlinePhoneIphone />,
    label: <Link to={ROUTES.DEVICE_MIRROR}>Màn hình điện thoại</Link>,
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
    key: ROUTES.PROXY,
    icon: <CloudServerOutlined />,
    label: <Link to={ROUTES.PROXY}>Proxy</Link>,
  },
  {
    key: ROUTES.PROVIDER_CONFIG,
    icon: <SettingOutlined />,
    label: <Link to={ROUTES.PROVIDER_CONFIG}>Cấu hình Provider</Link>,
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
  const realtimeStatus = useSignalRStatus(HUBS.devices)
  const statusMeta = realtimeStatusMeta[realtimeStatus]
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
          <div className="mb-4 rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-3">
            <div className="mb-1 text-xs font-medium text-[var(--text-tertiary)]">Trạng thái hệ thống</div>
            <div className="flex items-center justify-between gap-3">
              <span className="text-sm font-semibold text-[var(--text-primary)]">SignalR</span>
              <span
                className={`inline-flex shrink-0 items-center gap-1.5 rounded-full border px-3 py-1.5 text-xs font-semibold ${statusMeta.className}`}
              >
                <span className={`h-1.5 w-1.5 rounded-full ${statusMeta.dotClassName}`} />
                {statusMeta.label}
              </span>
            </div>
          </div>
        )}
        <Menu
          mode="inline"
          inlineCollapsed={isCollapsed}
          selectedKeys={[selectedKey]}
          items={menuItems}
          onClick={onNavigate}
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
