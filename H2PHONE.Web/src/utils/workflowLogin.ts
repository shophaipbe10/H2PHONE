import type { Dayjs } from 'dayjs'
import type { WorkflowFileItem, WorkflowFolderItem } from '@/types/workFlow.type'

export function isAutoLoginWorkflow(
  workflowId: string | undefined,
  workflows: ReadonlyArray<WorkflowFileItem>,
  folders: ReadonlyArray<WorkflowFolderItem>,
): boolean {
  const workflow = workflows.find((item) => item.id === workflowId)
  return Boolean(workflow
    && workflow.nodes.some((node) => node.type === 'workflow_cycle')
    && folders.some((folder) =>
      folder.id === workflow.folderId && folder.name.trim().toUpperCase() === 'AUTO LOGIN'))
}

export function getLoginRunOptions(values: { loginDate?: Dayjs }, enabled: boolean) {
  return enabled
    ? { loginDate: values.loginDate?.format('YYYY-MM-DD') }
    : {}
}
