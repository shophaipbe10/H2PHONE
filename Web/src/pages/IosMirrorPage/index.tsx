import { AppleOutlined } from '@ant-design/icons'
import { Radio } from 'antd'
import { useState } from 'react'
import PageSectionHeader from '@/components/PageSectionHeader'
import { useGetIosConnectionsQuery } from '@/services/ios.service'
import IosDeviceMirrorCard from '../IosPage/_components/IosDeviceMirrorCard'

export default function IosMirrorPage() {
  const { data: connections = [] } = useGetIosConnectionsQuery(undefined, { pollingInterval: 5000 })
  const [fps, setFps] = useState(30)

  return (
    <div className="flex w-full min-w-0 flex-col gap-4 pb-6">
      <PageSectionHeader
        icon={<AppleOutlined />}
        title="Chia sẻ màn hình iOS"
        description="Truyền màn hình H.264 qua H2Agent đã xác thực bằng USB hoặc Wi-Fi."
      />

      <div className="flex items-center gap-4">
        <span className="text-sm text-[var(--text-tertiary)]">FPS:</span>
        <Radio.Group value={fps} onChange={(e) => setFps(e.target.value)} buttonStyle="solid">
          <Radio.Button value={10}>10</Radio.Button>
          <Radio.Button value={15}>15</Radio.Button>
          <Radio.Button value={20}>20</Radio.Button>
          <Radio.Button value={30}>30</Radio.Button>
        </Radio.Group>
      </div>

      {connections.length === 0 ? (
        <div className="rounded-2xl border border-[#AAD6FF] bg-white p-8 text-center shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <p className="m-0 text-sm text-[var(--text-tertiary)]">
            Chưa có iPhone nào được kết nối. Vui lòng kết nối iPhone trước.
          </p>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {connections.map((connection) => (
            <IosDeviceMirrorCard key={connection.id} connection={connection} fps={fps} />
          ))}
        </div>
      )}
    </div>
  )
}
