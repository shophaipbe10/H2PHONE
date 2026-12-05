import { ROUTES } from '@/constants/routes'
import MainLayout from '@/layouts/MainLayout'
import ProviderConfigPage from '@/pages/ProviderConfigPage'
import DevicePage from '@/pages/DevicePage'
import BoxPage from '@/pages/BoxPage'
import WorkFlowPage from '@/pages/WorkFlowPage'
import StatisticsPage from '@/pages/StatisticsPage'
import IosPage from '@/pages/IosPage'
import IosMirrorPage from '@/pages/IosMirrorPage'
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
        <Route index element={<Navigate to={ROUTES.DEVICE_MIRROR} replace />} />
        <Route path={ROUTES.STATISTICS} element={<StatisticsPage />} />
        <Route path={ROUTES.PROXY_STATISTICS} element={<Navigate to={`${ROUTES.STATISTICS}?tab=proxy`} replace />} />
        <Route path={ROUTES.DEVICES} element={<DevicePage />} />
        <Route path={ROUTES.IOS} element={<IosPage />} />
        <Route path={ROUTES.IOS_MIRROR} element={<IosMirrorPage />} />
        <Route path={ROUTES.BOX} element={<BoxPage />} />
        <Route path={ROUTES.DEVICE_MIRROR} element={null} />
        <Route path={ROUTES.WORKFLOW} element={<WorkFlowPage />} />
        <Route path={ROUTES.PROVIDER_CONFIG} element={<ProviderConfigPage />} />
        {/* <Route path={ROUTES.API} element={<ComingSoonPage title="API" />} /> */}

        <Route path="*" element={<Navigate to={ROUTES.DEVICE_MIRROR} replace />} />
      </Route>
    </Routes>
  )
}
