import { ROUTES } from '@/constants/routes'
import {
  ApiOutlined,
  AppstoreOutlined,
  BarChartOutlined,
  CloudServerOutlined,
  PlayCircleOutlined,
  SettingOutlined,
} from '@ant-design/icons'
import { Layout, Menu } from 'antd'
import { Link, useLocation } from 'react-router-dom'

const { Sider: AntSider } = Layout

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
}

export default function Sidebar({ collapsed }: SidebarProps) {
  const location = useLocation()

  const selectedKey = menuItems.find((item) => location.pathname.startsWith(item.key))?.key || ROUTES.DEVICES

  return (
    <AntSider
      width={260}
      collapsedWidth={76}
      collapsed={collapsed}
      trigger={null}
      className="!fixed !left-0 !top-0 z-20 h-screen overflow-hidden border-r border-[var(--border-default)] !bg-[var(--bg-sidebar)]"
    >
      <div
        className={[
          'flex h-16 items-center border-b border-[var(--border-default)] px-4',
          collapsed ? 'justify-center !px-0' : 'gap-3',
        ].join(' ')}
      >
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[linear-gradient(135deg,var(--theme-primary),var(--theme-accent))] text-lg font-bold text-white shadow-[0_0_24px_rgba(42,170,125,0.32)]">
          H2
        </div>

        {!collapsed && (
          <div className="min-w-0">
            <div className="truncate text-base font-bold text-[var(--text-primary)]">H2 PHONE</div>
            <div className="truncate text-xs text-[var(--text-tertiary)]">Device Control Panel</div>
          </div>
        )}
      </div>

      <div className={collapsed ? 'px-2 py-4' : 'px-3 py-4'}>
        {!collapsed && (
          <div className="mb-4 rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-3">
            <div className="mb-1 text-xs font-medium text-[var(--text-tertiary)]">Trạng thái hệ thống</div>

            <div className="flex items-center justify-between">
              <span className="text-sm font-semibold text-[var(--text-primary)]">ADB Service</span>

              <span className="rounded-full border border-[var(--theme-primary)] px-2 py-0.5 text-xs font-semibold text-[var(--theme-primary)]">
                Online
              </span>
            </div>
          </div>
        )}

        <Menu
          mode="inline"
          inlineCollapsed={collapsed}
          selectedKeys={[selectedKey]}
          items={menuItems}
          className="custom-sidebar-menu !border-none !bg-transparent"
        />
      </div>
    </AntSider>
  )
}
