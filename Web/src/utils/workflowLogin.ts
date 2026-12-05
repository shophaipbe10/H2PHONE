import type { Dayjs } from 'dayjs'
import type { WorkflowFileItem } from '@/types/workFlow.type'

export function isAutoLoginWorkflow(
  workflowId: string | undefined,
  workflows: ReadonlyArray<WorkflowFileItem>,
): boolean {
  const workflow = workflows.find((item) => item.id === workflowId)
  return Boolean(workflow?.nodes.some((node) => {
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
