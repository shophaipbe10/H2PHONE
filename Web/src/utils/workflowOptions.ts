import type { WorkflowFileItem, WorkflowFolderItem } from '@/types/workFlow.type'

export const getGroupedWorkflowOptions = (
  workflows: ReadonlyArray<WorkflowFileItem>,
  folders: ReadonlyArray<WorkflowFolderItem>,
  unfiledLast = false,
) => {
  const folderById = new Map(folders.map((folder) => [folder.id, folder]))
  return workflows
    .map((workflow) => {
      const folder = folderById.get(workflow.folderId || '')
      return {
        label: workflow.name,
        value: workflow.id,
        group: folder?.name || 'Chưa xếp',
        sortOrder: unfiledLast && !workflow.folderId
          ? Number.MAX_SAFE_INTEGER
          : folder?.sortOrder ?? -1,
        workflowSortOrder: workflow.sortOrder ?? 0,
      }
    })
    .sort((first, second) =>
      first.sortOrder - second.sortOrder || first.workflowSortOrder - second.workflowSortOrder || first.label.localeCompare(second.label, 'vi'))
}
