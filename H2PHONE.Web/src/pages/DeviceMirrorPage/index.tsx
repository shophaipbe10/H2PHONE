import { Empty, message } from 'antd'
import { useCallback, useMemo, useState } from 'react'
import { useLocation } from 'react-router-dom'
import PageSkeleton from '@/components/PageSkeleton'
import { ROUTES } from '@/constants/routes'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { useDeleteOfflineDeviceMutation, useGetDevicesQuery } from '@/services/devices.service'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { notiError } from '@/utils/notiError'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'
import { getDeviceKey } from '@/utils/device'
import DeviceCommandModal from '../DevicePage/_components/DeviceCommandModal'
import DeviceWorkflowLogDrawer from '../DevicePage/_components/DeviceWorkflowLogDrawer'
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
  deviceIdVisible: true,
  screenGap: 16,
  smallScreenLayout: 'auto',
  fixedColumns: 4,
}

export default function DeviceMirrorPage() {
  const location = useLocation()
  const { data: devices = [], isLoading } = useGetDevicesQuery()
  const [deleteOfflineDevice] = useDeleteOfflineDeviceMutation()
  const { confirmDelete } = useDeleteConfirmAction()
  const [activeDevice, setActiveDevice] = useState<string | null>(null)
  const [commandDevices, setCommandDevices] = useState<string[]>([])
  const [logDevices, setLogDevices] = useState<string[]>([])
  const [displaySettings, setDisplaySettings] = useState(defaultDisplaySettings)
  const columnWidth = displaySettings.inactiveWidth + 6
  const isDeviceMirrorRoute = location.pathname === ROUTES.DEVICE_MIRROR
  const requestedStreamOptions = useMemo(
    () => ({ maxSize: displaySettings.inactiveQuality, maxFps: displaySettings.inactiveFps }),
    [displaySettings.inactiveFps, displaySettings.inactiveQuality],
  )
  const streamOptions = useDebouncedValue(requestedStreamOptions, 300)
  const handleActiveChange = useCallback((serial: string, active: boolean) => {
    setActiveDevice(active ? serial : null)
  }, [])
  const handleOpenAdb = useCallback((deviceId: string) => setCommandDevices([deviceId]), [])
  const handleDeleteOfflineDevice = useCallback((deviceId: string, deviceName: string) => {
    confirmDelete({
      title: 'Xoá thiết bị offline?',
      description: `Thiết bị ${deviceName} sẽ bị xoá khỏi danh sách. Nếu kết nối lại, thiết bị sẽ tự động được thêm lại.`,
      confirmText: 'Xoá thiết bị',
      onConfirm: async () => {
        try {
          await deleteOfflineDevice(deviceId).unwrap()
          message.success('Đã xoá thiết bị offline')
        } catch (error) {
          notiError(error, 'Không thể xoá thiết bị')
          return false
        }
      },
    })
  }, [confirmDelete, deleteOfflineDevice])

  return (
    <div>
      {isLoading ? (
        <PageSkeleton />
      ) : (
        <section className="relative h-[calc(100dvh-104px)] min-h-[680px] overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          {isDeviceMirrorRoute && (
            <div className="absolute right-4 top-4 z-[60]">
              <DeviceMirrorControlCenter
                devices={devices}
                value={displaySettings}
                onChange={setDisplaySettings}
                onOpenAdb={setCommandDevices}
                onOpenLogs={setLogDevices}
              />
            </div>
          )}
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
                  const deviceName = device.model || device.Model || serial
                  return (
                    <DeviceMirrorCard
                      key={serial}
                      serial={serial}
                      deviceName={deviceName}
                      deviceStatus={device.deviceStatus}
                      deviceStatusCode={device.status}
                      order={index + 1}
                      screenWidth={activeDevice === serial ? displaySettings.activeWidth : displaySettings.inactiveWidth}
                      labelOpacity={displaySettings.deviceLabelOpacity}
                      labelColor={displaySettings.deviceLabelColor}
                      deviceCodeVisible={displaySettings.deviceCodeVisible}
                      deviceIdVisible={displaySettings.deviceIdVisible}
                      streamOptions={streamOptions}
                      active={activeDevice === serial}
                      onActiveChange={handleActiveChange}
                      onOpenAdb={handleOpenAdb}
                      onDelete={() => handleDeleteOfflineDevice(serial, deviceName)}
                    />
                  )
                })}
              </div>
            )}
          </div>
        </section>
      )}

      {isDeviceMirrorRoute && (
        <>
          <DeviceCommandModal open={commandDevices.length > 0} deviceIds={commandDevices} onClose={() => setCommandDevices([])} />
          <DeviceWorkflowLogDrawer open={logDevices.length > 0} deviceIds={logDevices} onClose={() => setLogDevices([])} />
        </>
      )}
    </div>
  )
}
