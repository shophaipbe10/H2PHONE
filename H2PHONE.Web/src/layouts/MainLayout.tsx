import { Layout } from 'antd'
import { useEffect, useState } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import Sidebar from './Sidebar'
import Header from './Header'
import { useGetDevicesQuery } from '@/services/devices.service'
import { useGetRunningWorkflowsQuery } from '@/services/workFlow.service'
import DeleteConfirmModal from '@/components/DeleteConfirmModal'
import { DeleteConfirmContext } from '@/Providers/deleteConfirmContext'
import { useDeleteConfirm } from '@/hooks/useDeleteConfirm'
import { ROUTES } from '@/constants/routes'
import DeviceMirrorPage from '@/pages/DeviceMirrorPage'

export default function MainLayout() {
  const [collapsed, setCollapsed] = useState(false)
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false)
  const location = useLocation()
  const isDeviceMirrorRoute = location.pathname === ROUTES.DEVICE_MIRROR
  const [mirrorMounted, setMirrorMounted] = useState(isDeviceMirrorRoute)
  const { confirmDelete, deleteConfirmModalProps } = useDeleteConfirm()

  useGetDevicesQuery(undefined, {
    refetchOnFocus: false,
    refetchOnReconnect: false,
    refetchOnMountOrArgChange: false,
    selectFromResult: () => ({}),
  })

  useGetRunningWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    skipPollingIfUnfocused: true,
    refetchOnMountOrArgChange: true,
    selectFromResult: () => ({}),
  })

  useEffect(() => {
    if (!isDeviceMirrorRoute || mirrorMounted) return
    const mountTimer = window.setTimeout(() => setMirrorMounted(true), 0)
    return () => window.clearTimeout(mountTimer)
  }, [isDeviceMirrorRoute, mirrorMounted])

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
            {mirrorMounted && (
              <div className={isDeviceMirrorRoute ? 'block' : 'hidden'} aria-hidden={!isDeviceMirrorRoute}>
                <DeviceMirrorPage />
              </div>
            )}
            <div className={isDeviceMirrorRoute ? 'hidden' : 'block'}>
              <Outlet />
            </div>
          </main>
        </Layout>
      </Layout>
      {deleteConfirmModalProps.open && <DeleteConfirmModal {...deleteConfirmModalProps} />}
    </DeleteConfirmContext.Provider>
  )
}
