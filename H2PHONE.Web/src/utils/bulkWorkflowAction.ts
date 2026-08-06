import { message } from 'antd'
import type { DeviceActionLoading } from '@/types/devices.types'

export type BulkWorkflowAction = Exclude<DeviceActionLoading, 'run' | null>

const actionsInFlight = new Set<BulkWorkflowAction>()
const resultMessageKey = 'bulk-workflow-action-result'

export function beginBulkWorkflowAction(action: BulkWorkflowAction) {
  if (actionsInFlight.has(action)) return false

  actionsInFlight.add(action)
  return true
}

export function endBulkWorkflowAction(action: BulkWorkflowAction) {
  actionsInFlight.delete(action)
}

export function showBulkWorkflowActionResult(action: BulkWorkflowAction, successfulCount: number, totalCount: number) {
  // Clear any result left by an older bundle or another mounted action surface.
  message.destroy()

  if (action === 'stop' && successfulCount === 0) return

  message.success({
    key: resultMessageKey,
    content: `Đã gửi thao tác tới ${successfulCount}/${totalCount} thiết bị`,
    duration: 2,
  })
}
