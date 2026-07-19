import { Layout } from 'antd'
import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import Sidebar from './Sidebar'
import Header from './Header'

export default function MainLayout() {
  const [collapsed, setCollapsed] = useState(false)

  return (
    <Layout className="min-h-screen !bg-[var(--bg-base)] text-[var(--text-primary)]">
      <Sidebar collapsed={collapsed} />

      <Layout
        className="min-h-screen !bg-[var(--bg-base)] transition-all duration-300"
        style={{
          marginLeft: collapsed ? 76 : 260,
        }}
      >
        <Header collapsed={collapsed} onToggleCollapsed={() => setCollapsed((prev) => !prev)} />

        <main className="min-h-[calc(100vh-64px)] !bg-[var(--bg-base)] p-5">
          <Outlet />
        </main>
      </Layout>
    </Layout>
  )
}
