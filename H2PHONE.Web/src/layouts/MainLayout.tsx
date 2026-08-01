import { Layout } from 'antd'
import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import Sidebar from './Sidebar'
import Header from './Header'
import { useGetDevicesQuery } from '@/services/devices.service'
import DeleteConfirmModal from '@/components/DeleteConfirmModal'
import { DeleteConfirmContext } from '@/Providers/deleteConfirmContext'
import { useDeleteConfirm } from '@/hooks/useDeleteConfirm'

export default function MainLayout() {
  const [collapsed, setCollapsed] = useState(false)
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false)
  const { confirmDelete, deleteConfirmModalProps } = useDeleteConfirm()

  useGetDevicesQuery(undefined, {
    refetchOnFocus: false,
    refetchOnReconnect: false,
    refetchOnMountOrArgChange: false,
    selectFromResult: () => ({}),
  })

  return (
    <DeleteConfirmContext.Provider value={confirmDelete}>
      <Layout className="min-h-screen !bg-[var(--bg-base)] text-[var(--text-primary)]">
        <Sidebar collapsed={collapsed} mobileOpen={mobileSidebarOpen} onMobileClose={() => setMobileSidebarOpen(false)} />

        <Layout
          className={[
            'min-h-screen !bg-[var(--bg-base)] !ml-0 transition-all duration-300',
            collapsed ? 'lg:!ml-[76px]' : 'lg:!ml-[260px]',
          ].join(' ')}
        >
          <Header
            collapsed={collapsed}
            onToggleCollapsed={() => setCollapsed((prev) => !prev)}
            onOpenMobileSidebar={() => setMobileSidebarOpen(true)}
          />

          <main className="min-h-[calc(100vh-64px)] min-w-0 !bg-[var(--bg-base)] p-3 sm:p-4 lg:p-5">
            <Outlet />
          </main>
        </Layout>
      </Layout>
      {deleteConfirmModalProps.open && <DeleteConfirmModal {...deleteConfirmModalProps} />}
    </DeleteConfirmContext.Provider>
  )
}
