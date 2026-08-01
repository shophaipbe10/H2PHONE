import { ROUTES } from '@/constants/routes'
import MainLayout from '@/layouts/MainLayout'
import ProviderConfigPage from '@/pages/ProviderConfigPage'
import DevicePage from '@/pages/DevicePage'
import ProxyPage from '@/pages/ProxyPage'
import WorkFlowPage from '@/pages/WorkFlowPage'
import LinkQuotaStatisticsPage from '@/pages/LinkQuotaStatisticsPage'
import DeviceMirrorPage from '@/pages/DeviceMirrorPage'
import { Navigate, Route, Routes } from 'react-router-dom'

function ComingSoonPage({ title }: { title: string }) {
  return (
    <div className="rounded-2xl border border-[var(--border-default)] bg-[var(--bg-card)] p-5 text-[var(--text-primary)]">
      {title} đang phát triển
    </div>
  )
}

export default function AppRouter() {
  return (
    <Routes>
      <Route element={<MainLayout />}>
        <Route index element={<Navigate to={ROUTES.DEVICES} replace />} />
        <Route path={ROUTES.STATISTICS} element={<LinkQuotaStatisticsPage />} />
        <Route path={ROUTES.DEVICES} element={<DevicePage />} />
        <Route path={ROUTES.DEVICE_MIRROR} element={<DeviceMirrorPage />} />
        <Route path={ROUTES.WORKFLOW} element={<WorkFlowPage />} />
        <Route path={ROUTES.PROXY} element={<ProxyPage />} />
        <Route path={ROUTES.PROVIDER_CONFIG} element={<ProviderConfigPage />} />
        {/* <Route path={ROUTES.API} element={<ComingSoonPage title="API" />} /> */}

        <Route path="*" element={<Navigate to={ROUTES.DEVICES} replace />} />
      </Route>
    </Routes>
  )
}
