import { baseApi } from './baseApi'
import type { ApiResponse } from '@/types/apiResponse.type'
import type {
  AdbWorkflowPayload,
  RunWorkflowPayload,
  SaveWorkflowPayload,
  SaveWorkflowResponse,
  WorkflowFileItem,
  WorkflowFolderItem,
  WorkflowLogItem,
  RunningWorkflowInfo,
  WorkflowRunResult,
} from '@/types/workFlow.type'
import { startSignalRConnection } from '@/utils/signalRConnectionManager'
import { HUBS } from '@/constants/hubs'
import { getResponseData } from '@/utils/apiResponse'

export const workFlowApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getWorkflowFolders: builder.query<WorkflowFolderItem[], void>({
      query: () => ({ url: '/workflows/folders', method: 'GET' }),
      transformResponse: (response: WorkflowFolderItem[] | ApiResponse<WorkflowFolderItem[]>) => getResponseData(response) || [],
      providesTags: ['WorkFlow'],
    }),
    createWorkflowFolder: builder.mutation<WorkflowFolderItem, string>({
      query: (name) => ({ url: '/workflows/folders', method: 'POST', data: { name } }),
      invalidatesTags: ['WorkFlow'],
    }),
    renameWorkflowFolder: builder.mutation<void, { id: string; name: string }>({
      query: ({ id, name }) => ({ url: `/workflows/folders/${id}`, method: 'PUT', data: { name } }),
      invalidatesTags: ['WorkFlow'],
    }),
    deleteWorkflowFolder: builder.mutation<void, string>({
      query: (id) => ({ url: `/workflows/folders/${id}`, method: 'DELETE' }),
      invalidatesTags: ['WorkFlow'],
    }),
    moveWorkflowToFolder: builder.mutation<void, { id: string; folderId: string }>({
      query: ({ id, folderId }) => ({ url: `/workflows/${id}/folder`, method: 'PUT', data: { folderId } }),
      invalidatesTags: ['WorkFlow'],
    }),
    reorderWorkflowFolders: builder.mutation<void, string[]>({
      query: (folderIds) => ({ url: '/workflows/folders/order', method: 'PUT', data: { folderIds } }),
      invalidatesTags: ['WorkFlow'],
    }),
    reorderWorkflows: builder.mutation<void, { folderId: string; workflowIds: string[] }>({
      query: (data) => ({ url: '/workflows/order', method: 'PUT', data }),
      invalidatesTags: ['WorkFlow'],
    }),
    getWorkflows: builder.query<WorkflowFileItem[], void>({
      query: () => ({
        url: '/workflows',
        method: 'GET',
      }),
      transformResponse: (response: WorkflowFileItem[] | ApiResponse<WorkflowFileItem[]>) => {
        return getResponseData(response) || []
      },
      providesTags: ['WorkFlow'],
    }),

    getWorkflowById: builder.query<WorkflowFileItem | null, string>({
      query: (id) => ({
        url: `/workflows/${id}`,
        method: 'GET',
      }),
      transformResponse: (response: WorkflowFileItem | ApiResponse<WorkflowFileItem>) => {
        return getResponseData(response) || null
      },
      providesTags: (_result, _error, id) => [
        {
          type: 'WorkFlow',
          id,
        },
      ],
    }),

    saveWorkflow: builder.mutation<WorkflowFileItem, SaveWorkflowPayload>({
      query: (body) => ({
        url: '/workflows',
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: SaveWorkflowResponse | ApiResponse<WorkflowFileItem>) => {
        return getResponseData(response)
      },
      invalidatesTags: ['WorkFlow'],
    }),

    updateWorkflow: builder.mutation<WorkflowFileItem, SaveWorkflowPayload & { id: string }>({
      query: ({ id, ...body }) => ({
        url: `/workflows/${id}`,
        method: 'PUT',
        data: body,
      }),
      transformResponse: (response: SaveWorkflowResponse | ApiResponse<WorkflowFileItem>) => {
        return getResponseData(response)
      },
      invalidatesTags: (_result, _error, arg) => [
        'WorkFlow',
        {
          type: 'WorkFlow',
          id: arg.id,
        },
      ],
    }),

    deleteWorkflow: builder.mutation<{ message: string }, string>({
      query: (id) => ({
        url: `/workflows/${id}`,
        method: 'DELETE',
      }),
      invalidatesTags: ['WorkFlow'],
    }),

    runWorkflow: builder.mutation<WorkflowRunResult, RunWorkflowPayload>({
      query: (body) => ({
        url: '/workflows/run',
        method: 'POST',
        data: {
          runMode: 'sequential',
          ...body,
        },
      }),
      // The per-device action status is maintained by SignalR. Refetching the
      // complete device list here would erase that realtime-only state from
      // other workflows which are still running.
      invalidatesTags: ['RunningWorkflows', 'WorkflowLogs', 'LinkQuota'],
    }),

    getWorkflowLogs: builder.query<WorkflowLogItem[], void>({
      query: () => ({
        url: '/workflows/logs',
        method: 'GET',
      }),
      transformResponse: (response: WorkflowLogItem[] | ApiResponse<WorkflowLogItem[]>) => {
        return getResponseData(response) || []
      },
      providesTags: ['WorkflowLogs'],
      async onCacheEntryAdded(_arg, { updateCachedData, cacheDataLoaded, cacheEntryRemoved }) {
        await cacheDataLoaded
        const connection = await startSignalRConnection({ hubPath: HUBS.devices })

        const handleWorkflowLog = (payload: WorkflowLogItem) => {
          if (!payload?.id) return

          updateCachedData((draft) => {
            if (draft.some((item) => item.id === payload.id)) return
            draft.unshift(payload)
            if (draft.length > 1000) draft.length = 1000
          })
        }

        connection.on('OnWorkflowLog', handleWorkflowLog)
        await cacheEntryRemoved
        connection.off('OnWorkflowLog', handleWorkflowLog)
      },
    }),

    getRunningWorkflows: builder.query<string[], void>({
      query: () => ({
        url: '/workflows/running',
        method: 'GET',
      }),
      providesTags: ['RunningWorkflows'],
    }),

    getRunningWorkflowDetails: builder.query<RunningWorkflowInfo[], void>({
      query: () => ({
        url: '/workflows/running/details',
        method: 'GET',
      }),
      providesTags: ['RunningWorkflows'],
    }),

    getPendingStopAfterCycleWorkflows: builder.query<string[], void>({
      query: () => ({
        url: '/workflows/stop-after-cycle/pending',
        method: 'GET',
      }),
      providesTags: ['RunningWorkflows'],
    }),

    clearWorkflowLogs: builder.mutation<{ message: string }, void>({
      query: () => ({
        url: '/workflows/logs',
        method: 'DELETE',
      }),
      invalidatesTags: ['WorkflowLogs'],
    }),

    stopWorkflow: builder.mutation<{ success: boolean; message: string }, string>({
      query: (deviceId) => ({
        url: `/workflows/stop/${encodeURIComponent(deviceId)}`,
        method: 'POST',
      }),
      invalidatesTags: ['WorkflowLogs'],
    }),

    stopWorkflowAfterCycle: builder.mutation<{ success: boolean; message: string }, string>({
      query: (deviceId) => ({
        url: `/workflows/stop-after-cycle/${encodeURIComponent(deviceId)}`,
        method: 'POST',
      }),
      invalidatesTags: ['RunningWorkflows'],
    }),

    continueWorkflowAfterCycle: builder.mutation<{ success: boolean; message: string }, string>({
      query: (deviceId) => ({
        url: `/workflows/continue-after-cycle/${encodeURIComponent(deviceId)}`,
        method: 'POST',
      }),
      invalidatesTags: ['RunningWorkflows'],
    }),

    runWorkflowPayload: builder.mutation<
      WorkflowRunResult,
      { deviceIds: string[]; workflow: AdbWorkflowPayload; runMode?: 'sequential' | 'parallel' }
    >({
      query: ({ deviceIds, workflow, runMode = 'sequential' }) => ({
        url: '/workflows/run',
        method: 'POST',
        data: {
          deviceIds,
          nodes: workflow.nodes,
          edges: workflow.edges,
          runMode,
        },
      }),
      invalidatesTags: ['RunningWorkflows', 'WorkflowLogs', 'LinkQuota'],
    }),
  }),
})

export const {
  useGetWorkflowFoldersQuery,
  useCreateWorkflowFolderMutation,
  useRenameWorkflowFolderMutation,
  useDeleteWorkflowFolderMutation,
  useMoveWorkflowToFolderMutation,
  useReorderWorkflowFoldersMutation,
  useReorderWorkflowsMutation,
  useGetWorkflowsQuery,
  useGetWorkflowLogsQuery,
  useGetRunningWorkflowsQuery,
  useGetRunningWorkflowDetailsQuery,
  useGetPendingStopAfterCycleWorkflowsQuery,
  useClearWorkflowLogsMutation,
  useGetWorkflowByIdQuery,
  useSaveWorkflowMutation,
  useUpdateWorkflowMutation,
  useDeleteWorkflowMutation,
  useRunWorkflowMutation,
  useStopWorkflowMutation,
  useStopWorkflowAfterCycleMutation,
  useContinueWorkflowAfterCycleMutation,
  useRunWorkflowPayloadMutation,
} = workFlowApi
