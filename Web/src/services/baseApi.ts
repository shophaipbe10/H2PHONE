import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'

export const apiTagTypes = [
  'Devices',
  'Box',
  'BoxLogs',
  'DeviceConfig',
  'WorkFlow',
  'WorkflowLogs',
  'RunningWorkflows',
  'Options',
  'ProviderConfig',
  'ProviderBalances',
  'LinkQuota',
  'ProxyHistory',
  'IosDevices',
  'IosConnections',
] as const

export const baseApi = createApi({
  reducerPath: 'api',
  baseQuery: axiosBaseQuery({ baseUrl: '/api' }),
  tagTypes: apiTagTypes,
  endpoints: () => ({}),
})
