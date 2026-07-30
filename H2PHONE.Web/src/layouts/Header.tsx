import { MenuFoldOutlined, MenuUnfoldOutlined } from '@ant-design/icons'
import { Avatar, Dropdown, Layout } from 'antd'

const { Header: AntHeader } = Layout

type HeaderProps = {
  collapsed: boolean
  onToggleCollapsed: () => void
  onOpenMobileSidebar: () => void
}

export default function Header({ collapsed, onToggleCollapsed, onOpenMobileSidebar }: HeaderProps) {
  return (
    <AntHeader className="sticky top-0 z-50 flex !h-16 items-center justify-between border-b border-[var(--border-default)] !bg-[var(--bg-navbar)] !px-3 backdrop-blur-xl sm:!px-4 lg:!px-5">
      <div className="flex min-w-0 items-center gap-2 sm:gap-3">
        <button
          type="button"
          onClick={onOpenMobileSidebar}
          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl text-[var(--text-secondary)] transition hover:bg-[var(--bg-hover)] hover:text-[var(--theme-primary)] lg:hidden"
        >
          <MenuUnfoldOutlined />
        </button>
        <button
          type="button"
          onClick={onToggleCollapsed}
          className="hidden h-10 w-10 shrink-0 items-center justify-center rounded-xl text-[var(--text-secondary)] transition hover:bg-[var(--bg-hover)] hover:text-[var(--theme-primary)] lg:flex"
        >
          <span className="text-lg leading-none text-[var(--text-secondary)]">
            {collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
          </span>
        </button>

        <div className="min-w-0">
          <h1 className="mb-0 truncate text-base font-bold leading-5 text-[var(--text-primary)] sm:text-lg">Dashboard thiết bị</h1>
          <div className="mt-1 hidden truncate text-xs text-[var(--text-tertiary)] sm:block">Quản lý ADB, flow, proxy và log theo thời gian thực</div>
        </div>
      </div>

      <div className="ml-2 flex shrink-0 items-center gap-3">
        <Dropdown
          menu={{
            items: [
              { key: 'profile', label: 'Tài khoản' },
              { key: 'settings', label: 'Cài đặt' },
            ],
          }}
          placement="bottomRight"
        >
          <div className="flex cursor-pointer items-center gap-2 rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-1.5 transition hover:border-[var(--border-hover)] sm:px-3 sm:py-2">
            <Avatar
              style={{
                background: 'linear-gradient(135deg, var(--theme-primary), var(--theme-accent))',
              }}
            >
              H
            </Avatar>

            <div className="hidden text-left md:block">
              <div className="text-sm font-semibold leading-4 text-[var(--text-primary)]">Hải</div>
              <div className="text-xs text-[var(--theme-primary)]">Admin</div>
            </div>
          </div>
        </Dropdown>
      </div>
    </AntHeader>
  )
}
