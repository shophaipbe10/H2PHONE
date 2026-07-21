import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { AdbWorkflowEdge, AdbWorkflowNode, AdbWorkflowPayload } from '@/types/workFlow.type'

export type WorkflowFileItem = {
  id: string
  name: string
  nodes: AdbWorkflowNode[]
  edges: AdbWorkflowEdge[]
  createdAt?: string
  updatedAt?: string
}

export type SaveWorkflowPayload = {
  id?: string
  name: string
  nodes: AdbWorkflowNode[]
  edges: AdbWorkflowEdge[]
}

export type RunWorkflowPayload = {
  deviceIds: string[]
  workflowId?: string
  nodes?: AdbWorkflowNode[]
  edges?: AdbWorkflowEdge[]
  runMode?: 'sequential' | 'parallel'
}

export type WorkflowRunResult = {
  message: string
  stopped?: boolean
  total: number
  results: Array<{
    deviceId: string
    success: boolean
    message: string
    variables?: Record<string, any>
    logs?: any[]
  }>
}

type SaveWorkflowResponse = {
  message: string
  data: WorkflowFileItem
}

export const workFlowApi = createApi({
  reducerPath: 'workFlowApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/workflows' }),
  tagTypes: ['WorkFlow'],
  endpoints: (builder) => ({
    getWorkflows: builder.query<WorkflowFileItem[], void>({
      query: () => ({
        url: '',
        method: 'GET',
      }),
      transformResponse: (response: WorkflowFileItem[] | ApiResponse<WorkflowFileItem[]>) => {
        if (Array.isArray(response)) return response

        return response.data || []
      },
      providesTags: ['WorkFlow'],
    }),

    getWorkflowById: builder.query<WorkflowFileItem | null, string>({
      query: (id) => ({
        url: `/${id}`,
        method: 'GET',
      }),
      transformResponse: (response: WorkflowFileItem | ApiResponse<WorkflowFileItem>) => {
        if ('data' in response) return response.data || null

        return response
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
        url: '',
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: SaveWorkflowResponse | ApiResponse<WorkflowFileItem>) => {
        return response.data
      },
      invalidatesTags: ['WorkFlow'],
    }),

    updateWorkflow: builder.mutation<WorkflowFileItem, SaveWorkflowPayload & { id: string }>({
      query: ({ id, ...body }) => ({
        url: `/${id}`,
        method: 'PUT',
        data: body,
      }),
      transformResponse: (response: SaveWorkflowResponse | ApiResponse<WorkflowFileItem>) => {
        return response.data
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
        url: `/${id}`,
        method: 'DELETE',
      }),
      invalidatesTags: ['WorkFlow'],
    }),

    runWorkflow: builder.mutation<WorkflowRunResult, RunWorkflowPayload>({
      query: (body) => ({
        url: '/run',
        method: 'POST',
        data: {
          runMode: 'sequential',
          ...body,
        },
      }),
    }),

    stopWorkflow: builder.mutation<{ success: boolean; message: string }, string>({
      query: (deviceId) => ({
        url: `/stop/${encodeURIComponent(deviceId)}`,
        method: 'POST',
      }),
    }),

    runWorkflowPayload: builder.mutation<
      WorkflowRunResult,
      { deviceIds: string[]; workflow: AdbWorkflowPayload; runMode?: 'sequential' | 'parallel' }
    >({
      query: ({ deviceIds, workflow, runMode = 'sequential' }) => ({
        url: '/run',
        method: 'POST',
        data: {
          deviceIds,
          nodes: workflow.nodes,
          edges: workflow.edges,
          runMode,
        },
      }),
    }),
  }),
})

export const {
  useGetWorkflowsQuery,
  useGetWorkflowByIdQuery,
  useSaveWorkflowMutation,
  useUpdateWorkflowMutation,
  useDeleteWorkflowMutation,
  useRunWorkflowMutation,
  useStopWorkflowMutation,
  useRunWorkflowPayloadMutation,
} = workFlowApi
