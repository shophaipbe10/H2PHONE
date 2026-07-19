import { MenuFoldOutlined, MenuUnfoldOutlined } from '@ant-design/icons'
import { Avatar, Dropdown, Layout } from 'antd'

const { Header: AntHeader } = Layout

type HeaderProps = {
  collapsed: boolean
  onToggleCollapsed: () => void
}

export default function Header({ collapsed, onToggleCollapsed }: HeaderProps) {
  return (
    <AntHeader className="sticky top-0 z-10 flex !h-16 items-center justify-between border-b border-[var(--border-default)] !bg-[var(--bg-navbar)] !px-5 backdrop-blur-xl">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onToggleCollapsed}
          className="flex h-10 w-10 items-center justify-center rounded-xl text-[var(--text-secondary)] transition hover:bg-[var(--bg-hover)] hover:text-[var(--theme-primary)]"
        >
          <span className="text-lg leading-none text-[var(--text-secondary)]">
            {collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
          </span>
        </button>

        <div>
          <h1 className="mb-0 text-lg font-bold leading-5 text-[var(--text-primary)]">Dashboard thiết bị</h1>
          <div className="mt-1 text-xs text-[var(--text-tertiary)]">Quản lý ADB, flow, proxy và log theo thời gian thực</div>
        </div>
      </div>

      <div className="flex items-center gap-3">
        <Dropdown
          menu={{
            items: [
              { key: 'profile', label: 'Tài khoản' },
              { key: 'settings', label: 'Cài đặt' },
            ],
          }}
          placement="bottomRight"
        >
          <div className="flex cursor-pointer items-center gap-2 rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] px-3 py-2 transition hover:border-[var(--border-hover)]">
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
