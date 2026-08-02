import { Empty } from 'antd'
import { useState } from 'react'
import PageSkeleton from '@/components/PageSkeleton'
import { useGetDevicesQuery } from '@/services/devices.service'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'
import { getDeviceKey } from '@/utils/device'
import DeviceCommandModal from '../DevicePage/_components/DeviceCommandModal'
import DeviceMirrorControlCenter from './_components/DeviceMirrorControlCenter'
import DeviceMirrorCard from './_components/DeviceMirrorCard'

const defaultDisplaySettings: DeviceMirrorDisplaySettings = {
  activeWidth: 360,
  inactiveWidth: 240,
  inactiveQuality: 1080,
  inactiveFps: 30,
  deviceLabelOpacity: 1,
  deviceLabelColor: '#38BDF8',
  deviceCodeVisible: true,
  deviceIdVisible: false,
  screenGap: 16,
  smallScreenLayout: 'auto',
  fixedColumns: 4,
}

export default function DeviceMirrorPage() {
  const { data: devices = [], isLoading } = useGetDevicesQuery()
  const [activeDevice, setActiveDevice] = useState<string | null>(null)
  const [commandDevices, setCommandDevices] = useState<string[]>([])
  const [displaySettings, setDisplaySettings] = useState(defaultDisplaySettings)
  const columnWidth = displaySettings.inactiveWidth + 6

  return (
    <div>
      {isLoading ? (
        <PageSkeleton />
      ) : (
        <section className="relative h-[calc(100dvh-104px)] min-h-[680px] overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div className="absolute right-4 top-4 z-[60]">
            <DeviceMirrorControlCenter
              devices={devices}
              value={displaySettings}
              onChange={setDisplaySettings}
              onOpenAdb={setCommandDevices}
            />
          </div>
          <div className="h-full overflow-auto px-5 pb-5 pt-7 sm:px-7 sm:pb-7 sm:pt-8">
            {devices.length === 0 ? (
              <div className="flex h-full min-h-96 items-center justify-center">
                <Empty description="Chưa có thiết bị kết nối" />
              </div>
            ) : (
              <div
                className="grid content-start justify-start transition-[gap] duration-200"
                style={{
                  gap: displaySettings.screenGap,
                  gridTemplateColumns: `repeat(auto-fill, ${columnWidth}px)`,
                }}
              >
                {devices.map((device, index) => {
                  const serial = getDeviceKey(device)
                  return (
                    <DeviceMirrorCard
                      key={serial}
                      device={device}
                      order={index + 1}
                      screenWidth={activeDevice === serial ? displaySettings.activeWidth : displaySettings.inactiveWidth}
                      labelOpacity={displaySettings.deviceLabelOpacity}
                      labelColor={displaySettings.deviceLabelColor}
                      deviceCodeVisible={displaySettings.deviceCodeVisible}
                      deviceIdVisible={displaySettings.deviceIdVisible}
                      streamOptions={{
                        maxSize: displaySettings.inactiveQuality,
                        maxFps: displaySettings.inactiveFps,
                      }}
                      active={activeDevice === serial}
                      onActiveChange={(active) => setActiveDevice(active ? serial : null)}
                      onOpenAdb={(deviceId) => setCommandDevices([deviceId])}
                    />
                  )
                })}
              </div>
            )}
          </div>
        </section>
      )}

      <DeviceCommandModal open={commandDevices.length > 0} deviceIds={commandDevices} onClose={() => setCommandDevices([])} />
    </div>
  )
}
