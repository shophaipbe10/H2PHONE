import { MobileOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty } from 'antd'
import { useState } from 'react'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import PageSectionHeader from '@/components/PageSectionHeader'
import PageSkeleton from '@/components/PageSkeleton'
import { useGetDevicesQuery } from '@/services/devices.service'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'
import { getDeviceKey } from '@/utils/device'
import DeviceCommandDrawer from '../DevicePage/_components/DeviceCommandDrawer'
import DeviceMirrorCard from './_components/DeviceMirrorCard'
import DisplaySettingsPopover from './_components/DisplaySettingsPopover'

const defaultDisplaySettings: DeviceMirrorDisplaySettings = {
  activeWidth: 360,
  inactiveWidth: 240,
  inactiveQuality: 960,
  inactiveFps: 30,
}

export default function DeviceMirrorPage() {
  const { data: devices = [], isLoading, refetch } = useGetDevicesQuery()
  const [activeDevice, setActiveDevice] = useState<string | null>(null)
  const [commandDevice, setCommandDevice] = useState<string | null>(null)
  const [displaySettings, setDisplaySettings] = useState(defaultDisplaySettings)
  const columnWidth = displaySettings.inactiveWidth + 6

  return (
    <div className="flex flex-col gap-4">
      <PageSectionHeader
        icon={<MobileOutlined />}
        title="Màn hình thiết bị"
        description={`Theo dõi và điều khiển trực tiếp ${devices.length} thiết bị đang kết nối`}
        actions={
          <>
            <Badge tone="blue">scrcpy 4.1</Badge>
            <DisplaySettingsPopover value={displaySettings} onChange={setDisplaySettings} />
            <ActionButton variant="secondary" icon={<ReloadOutlined />} onClick={() => void refetch()}>
              Làm mới
            </ActionButton>
          </>
        }
      />

      {isLoading ? (
        <PageSkeleton />
      ) : (
        <section className="h-[calc(100dvh-170px)] min-h-[680px] overflow-auto rounded-2xl border border-[#AAD6FF] bg-white px-5 pb-5 pt-7 shadow-[0px_4px_4px_0px_#ACC9FF99] sm:px-7 sm:pb-7 sm:pt-8">
          {devices.length === 0 ? (
            <div className="flex h-full min-h-96 items-center justify-center">
              <Empty description="Chưa có thiết bị kết nối" />
            </div>
          ) : (
            <div
              className="grid content-start justify-start transition-[gap] duration-200"
              style={{
                gap: 16,
                gridTemplateColumns: `repeat(auto-fill, ${columnWidth}px)`,
              }}
            >
              {devices.map((device) => {
                const serial = getDeviceKey(device)
                return (
                  <DeviceMirrorCard
                    key={serial}
                    device={device}
                    screenWidth={activeDevice === serial ? displaySettings.activeWidth : displaySettings.inactiveWidth}
                    streamOptions={{
                      maxSize: activeDevice === serial ? 1600 : displaySettings.inactiveQuality,
                      maxFps: activeDevice === serial ? 60 : displaySettings.inactiveFps,
                    }}
                    active={activeDevice === serial}
                    onActiveChange={(active) => setActiveDevice(active ? serial : null)}
                    onOpenAdb={setCommandDevice}
                  />
                )
              })}
            </div>
          )}
        </section>
      )}

      <DeviceCommandDrawer
        open={Boolean(commandDevice)}
        deviceIds={commandDevice ? [commandDevice] : []}
        onClose={() => setCommandDevice(null)}
      />
    </div>
  )
}
