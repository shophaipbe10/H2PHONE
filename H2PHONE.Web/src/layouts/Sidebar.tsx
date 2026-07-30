import { ROUTES } from '@/constants/routes'
import { IMAGES } from '@/constants/IMAGES'
import {
  ApiOutlined,
  AppstoreOutlined,
  BarChartOutlined,
  CloudServerOutlined,
  PlayCircleOutlined,
  SettingOutlined,
} from '@ant-design/icons'
import { Drawer, Image, Layout, Menu } from 'antd'
import { Link, useLocation } from 'react-router-dom'
import { HUBS } from '@/constants/hubs'
import { useSignalRStatus, type RealtimeStatus } from '@/hooks/useSignalRStatus'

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
    key: ROUTES.DEVICES,
    icon: <AppstoreOutlined />,
    label: <Link to={ROUTES.DEVICES}>Thiết bị</Link>,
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
  {
    key: ROUTES.STATISTICS,
    icon: <BarChartOutlined />,
    label: <Link to={ROUTES.STATISTICS}>Thống kê</Link>,
  },
  {
    key: ROUTES.API,
    icon: <ApiOutlined />,
    label: <Link to={ROUTES.API}>API</Link>,
  },
]

type SidebarProps = {
  collapsed: boolean
  mobileOpen: boolean
  onMobileClose: () => void
}

export default function Sidebar({ collapsed, mobileOpen, onMobileClose }: SidebarProps) {
  const location = useLocation()
  const realtimeStatus = useSignalRStatus(HUBS.devices)
  const statusMeta = realtimeStatusMeta[realtimeStatus]

  const selectedKey = menuItems.find((item) => location.pathname.startsWith(item.key))?.key || ROUTES.DEVICES

  const sidebarContent = (isCollapsed: boolean, onNavigate?: () => void) => (
    <>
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
      <div className={isCollapsed ? 'px-2 py-4' : 'px-3 py-4'}>
        {!isCollapsed && (
          <div className="mb-4 rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-3">
            <div className="mb-1 text-xs font-medium text-[var(--text-tertiary)]">Trạng thái hệ thống</div>
            <div className="flex items-center justify-between gap-3">
              <span className="text-sm font-semibold text-[var(--text-primary)]">ADB thời gian thực</span>
              <span
                className={`inline-flex shrink-0 items-center gap-1.5 rounded-full border px-2 py-0.5 text-xs font-semibold ${statusMeta.className}`}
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
      </div>
    </>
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
