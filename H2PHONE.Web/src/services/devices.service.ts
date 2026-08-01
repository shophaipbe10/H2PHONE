import { createApi } from '@reduxjs/toolkit/query/react'
import type {
  ChangeDeviceInfoPayload,
  DeviceConfigModel,
  DeviceConnectionPayload,
  DeviceModelChangedPayload,
  DeviceModelWithRealtime,
  DeviceRealtimePayload,
} from '@/types/devices.types'
import { axiosBaseQuery } from '@/utils/baseQuery'
import { startSignalRConnection } from '@/utils/signalRConnectionManager'
import { HUBS } from '@/constants/hubs'
import type { ApiResponse } from '@/types/apiResponse.type'
import { getDeviceKey } from '@/pages/DevicePage/helper'

const patchDeviceActionStatus = (draft: DeviceModelWithRealtime[], payload: DeviceRealtimePayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.descriptionStatus = payload.descriptionStatus
  device.errorMessage = payload.errorMessage ?? null
  device.updatedAt = payload.updatedAt
}

const patchDeviceConnectionStatus = (draft: DeviceModelWithRealtime[], payload: DeviceConnectionPayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.deviceStatus = payload.deviceStatus
  device.updatedAt = payload.updatedAt
}

const patchDeviceModel = (draft: DeviceModelWithRealtime[], payload: DeviceModelChangedPayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.model = payload.model ?? ''
  device.updatedAt = payload.updatedAt
}

export const devicesApi = createApi({
  reducerPath: 'devicesApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/devices' }),
  tagTypes: ['Devices'],
  endpoints: (builder) => ({
    getDevices: builder.query<DeviceModelWithRealtime[], void>({
      query: () => ({
        url: '',
        method: 'GET',
      }),
      keepUnusedDataFor: 60 * 60,
      transformResponse: (response: ApiResponse<DeviceModelWithRealtime[]>) => {
        return response.data || []
      },
      providesTags: ['Devices'],

      async onCacheEntryAdded(_arg, { updateCachedData, cacheDataLoaded, cacheEntryRemoved }) {
        await cacheDataLoaded

        const connection = await startSignalRConnection({
          hubPath: HUBS.devices,
        })

        const handleDeviceStatusChanged = (payload: DeviceRealtimePayload) => {
          console.log('OnDeviceStatusChanged:', payload)

          if (!payload?.deviceId) return

          updateCachedData((draft) => {
            patchDeviceActionStatus(draft, payload)
          })
        }

        const handleDeviceConnectionChanged = (payload: DeviceConnectionPayload) => {
          console.log('OnDeviceConnectionChanged:', payload)

          if (!payload?.deviceId) return

          updateCachedData((draft) => {
            patchDeviceConnectionStatus(draft, payload)
          })
        }

        const handleDeviceModelChanged = (payload: DeviceModelChangedPayload) => {
          console.log('OnChangeModel:', payload)

          if (!payload?.deviceId) return

          updateCachedData((draft) => {
            patchDeviceModel(draft, payload)
          })
        }

        connection.on('OnDeviceStatusChanged', handleDeviceStatusChanged)
        connection.on('OnDeviceConnectionChanged', handleDeviceConnectionChanged)
        connection.on('OnChangeModel', handleDeviceModelChanged)

        await cacheEntryRemoved

        connection.off('OnDeviceStatusChanged', handleDeviceStatusChanged)
        connection.off('OnDeviceConnectionChanged', handleDeviceConnectionChanged)
        connection.off('OnChangeModel', handleDeviceModelChanged)
      },
    }),

    randomDeviceInfo: builder.mutation<DeviceModelWithRealtime, { deviceId: string; body: any }>({
      query: ({ deviceId, body }) => ({
        url: `/${deviceId}/random`,
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: ApiResponse<DeviceModelWithRealtime>) => {
        return response.data
      },
    }),

    changeDeviceInfo: builder.mutation<
      any,
      {
        deviceId: string
        body: ChangeDeviceInfoPayload
      }
    >({
      query: ({ deviceId, body }) => ({
        url: `/${deviceId}/change`,
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: ApiResponse<any>) => {
        return response.data
      },
    }),

    getDeviceConfig: builder.query<DeviceConfigModel, string>({
      query: (deviceId) => ({
        url: `/${deviceId}/config`,
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<DeviceConfigModel>) => {
        return response.data
      },
    }),

    saveDeviceConfig: builder.mutation<DeviceConfigModel, { deviceId: string; body: DeviceConfigModel }>({
      query: ({ deviceId, body }) => ({
        url: `/${deviceId}/config`,
        method: 'PUT',
        data: body,
      }),
      transformResponse: (response: ApiResponse<DeviceConfigModel>) => {
        return response.data
      },
    }),

    runDeviceCommand: builder.mutation<
      { deviceId: string; output: string },
      { deviceId: string; tool: 'adb' | 'scrcpy'; command: string }
    >({
      query: ({ deviceId, tool, command }) => ({
        url: `/${encodeURIComponent(deviceId)}/command`,
        method: 'POST',
        data: { tool, command },
      }),
      transformResponse: (response: ApiResponse<{ deviceId: string; output: string }>) => response.data,
    }),
  }),
})

export const {
  useGetDevicesQuery,
  useRandomDeviceInfoMutation,
  useChangeDeviceInfoMutation,
  useGetDeviceConfigQuery,
  useSaveDeviceConfigMutation,
  useRunDeviceCommandMutation,
} = devicesApi
