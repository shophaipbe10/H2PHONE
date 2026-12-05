import { baseApi } from './baseApi'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { BoxLog, BoxMode, BoxScanProgress, BoxStatus } from '@/types/box.type'
import { getResponseData } from '@/utils/apiResponse'
import { HUBS } from '@/constants/hubs'
import { startSignalRConnection } from '@/utils/signalRConnectionManager'

const statusResponse = (response: ApiResponse<BoxStatus>) => getResponseData(response)

export const boxApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getBoxPorts: builder.query<string[], void>({
      query: () => ({ url: '/box/ports', method: 'GET' }),
      transformResponse: (response: ApiResponse<string[]>) => getResponseData(response),
    }),
    getBoxStatus: builder.query<BoxStatus, void>({
      query: () => ({ url: '/box', method: 'GET' }),
      transformResponse: statusResponse,
      providesTags: ['Box'],
      async onCacheEntryAdded(_arg, { updateCachedData, cacheDataLoaded, cacheEntryRemoved }) {
        await cacheDataLoaded
        const connection = await startSignalRConnection({ hubPath: HUBS.devices })
        const handleStatus = (status: BoxStatus) => updateCachedData(() => status)
        connection.on('OnBoxStatus', handleStatus)
        await cacheEntryRemoved
        connection.off('OnBoxStatus', handleStatus)
      },
    }),
    getBoxLogs: builder.query<BoxLog[], void>({
      query: () => ({ url: '/box/logs', method: 'GET' }),
      transformResponse: (response: ApiResponse<BoxLog[]>) => getResponseData(response),
      providesTags: ['BoxLogs'],
      async onCacheEntryAdded(_arg, { updateCachedData, cacheDataLoaded, cacheEntryRemoved }) {
        await cacheDataLoaded
        const connection = await startSignalRConnection({ hubPath: HUBS.devices })
        const handleLogs = (logs: BoxLog[]) => updateCachedData(() => logs)
        connection.on('OnBoxLogs', handleLogs)
        await cacheEntryRemoved
        connection.off('OnBoxLogs', handleLogs)
      },
    }),
    clearBoxLogs: builder.mutation<void, void>({
      query: () => ({ url: '/box/logs', method: 'DELETE' }),
      invalidatesTags: ['BoxLogs'],
    }),
    connectBox: builder.mutation<BoxStatus, string>({
      query: (portName) => ({ url: '/box/connect', method: 'POST', data: { portName } }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    disconnectBox: builder.mutation<BoxStatus, void>({
      query: () => ({ url: '/box/disconnect', method: 'POST' }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    refreshBox: builder.mutation<BoxStatus, void>({
      query: () => ({ url: '/box/refresh', method: 'POST' }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    scanBoxAdbOrder: builder.mutation<BoxStatus, void>({
      query: () => ({ url: '/box/scan-adb-order', method: 'POST' }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    getBoxScanProgress: builder.query<BoxScanProgress, void>({
      query: () => ({ url: '/box/scan-adb-order/progress', method: 'GET' }),
      transformResponse: (response: ApiResponse<BoxScanProgress>) => getResponseData(response),
    }),
    setBoxMode: builder.mutation<BoxStatus, { channel: number | null; mode: BoxMode }>({
      query: (data) => ({ url: '/box/mode', method: 'POST', data }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    rebootBox: builder.mutation<BoxStatus, { channel: number | null }>({
      query: (data) => ({ url: '/box/reboot', method: 'POST', data }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    setBoxFanSpeed: builder.mutation<BoxStatus, number>({
      query: (speed) => ({ url: '/box/fan-speed', method: 'POST', data: { speed } }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
    setBoxDefaultMode: builder.mutation<BoxStatus, BoxMode>({
      query: (mode) => ({ url: '/box/default-mode', method: 'POST', data: { mode } }),
      transformResponse: statusResponse,
      invalidatesTags: ['Box'],
    }),
  }),
})

export const {
  useGetBoxPortsQuery,
  useGetBoxStatusQuery,
  useGetBoxLogsQuery,
  useClearBoxLogsMutation,
  useConnectBoxMutation,
  useDisconnectBoxMutation,
  useRefreshBoxMutation,
  useScanBoxAdbOrderMutation,
  useGetBoxScanProgressQuery,
  useSetBoxModeMutation,
  useRebootBoxMutation,
  useSetBoxFanSpeedMutation,
  useSetBoxDefaultModeMutation,
} = boxApi
