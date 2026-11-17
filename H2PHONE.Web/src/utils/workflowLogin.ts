import type { Dayjs } from 'dayjs'
import type { WorkflowFileItem, WorkflowFolderItem } from '@/types/workFlow.type'

export function isAutoLoginWorkflow(
  workflowId: string | undefined,
  workflows: ReadonlyArray<WorkflowFileItem>,
  folders: ReadonlyArray<WorkflowFolderItem>,
): boolean {
  const workflow = workflows.find((item) => item.id === workflowId)
  return Boolean(workflow
    && folders.some((folder) => folder.id === workflow.folderId && folder.name.trim().toUpperCase() === 'AUTO LOGIN')
    && workflow.nodes.some((node) => {
      if (node.type !== 'workflow_cycle') return false
      const cycle = node.config?.workflowCycle
      return cycle?.defaultRunType === 'login'
        || cycle?.rules?.some((rule) => rule.enabled !== false && rule.runType === 'login')
    }))
}

export function getLoginRunOptions(values: { loginDate?: Dayjs }, enabled: boolean) {
  return enabled
    ? { loginDate: values.loginDate?.format('YYYY-MM-DD') }
    : {}
}
