import { BarChartOutlined, CloudServerOutlined } from '@ant-design/icons'
import { useSearchParams } from 'react-router-dom'
import NavigationTabs from '@/components/NavigationTabs'
import LinkQuotaStatisticsPage from '@/pages/LinkQuotaStatisticsPage'
import ProxyStatisticsPage from '@/pages/ProxyStatisticsPage'

export default function StatisticsPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const activeKey = searchParams.get('tab') === 'proxy' ? 'proxy' : 'linkquota'

  return (
    <NavigationTabs
      activeKey={activeKey}
      onChange={(key) => {
        const next = new URLSearchParams(searchParams)
        if (key === 'proxy') next.set('tab', 'proxy')
        else next.delete('tab')
        setSearchParams(next)
      }}
      items={[
        { key: 'linkquota', label: 'Code', icon: <BarChartOutlined />, children: <LinkQuotaStatisticsPage /> },
        { key: 'proxy', label: 'Proxy', icon: <CloudServerOutlined />, children: <ProxyStatisticsPage /> },
      ]}
    />
  )
}
