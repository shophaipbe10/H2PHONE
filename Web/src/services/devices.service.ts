import type {
  ChangeDeviceInfoPayload,
  DeviceConfigModel,
  DeviceConnectionPayload,
  DeviceModelChangedPayload,
  DeviceModelWithRealtime,
  DeviceRealtimePayload,
} from '@/types/devices.types'
import { baseApi } from './baseApi'
import { startSignalRConnection } from '@/utils/signalRConnectionManager'
import { HUBS } from '@/constants/hubs'
import type { ApiResponse } from '@/types/apiResponse.type'
import { patchDeviceActionStatus, patchDeviceConnectionStatus, patchDeviceModel } from '@/cache/deviceCache'
import { getResponseData } from '@/utils/apiResponse'
import { getDeviceKey } from '@/utils/device'

export const devicesApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getDevices: builder.query<DeviceModelWithRealtime[], void>({
      query: () => ({
        url: '/devices',
        method: 'GET',
      }),
      keepUnusedDataFor: 60 * 60,
      transformResponse: (response: ApiResponse<DeviceModelWithRealtime[]>) => {
        return getResponseData(response) || []
      },
      merge: (currentDevices, refreshedDevices) => {
        const realtimeByDevice = new Map(currentDevices.map((device) => [getDeviceKey(device).toLowerCase(), device]))
        return refreshedDevices.map((device) => {
          const previous = realtimeByDevice.get(getDeviceKey(device).toLowerCase())
          return previous && device.descriptionStatus == null
            ? { ...device, descriptionStatus: previous.descriptionStatus, errorMessage: previous.errorMessage, updatedAt: previous.updatedAt }
            : device
        })
      },
      providesTags: ['Devices'],

      async onCacheEntryAdded(_arg, { dispatch, updateCachedData, cacheDataLoaded, cacheEntryRemoved }) {
        await cacheDataLoaded

        const connection = await startSignalRConnection({
          hubPath: HUBS.devices,
        })

        const handleDeviceStatusChanged = (payload: DeviceRealtimePayload) => {
          if (!payload?.deviceId) return

          updateCachedData((draft) => {
            patchDeviceActionStatus(draft, payload)
          })
        }

        const handleDeviceConnectionChanged = (payload: DeviceConnectionPayload) => {
          if (!payload?.deviceId) return

          let isNewDevice = false
          updateCachedData((draft) => {
            isNewDevice = patchDeviceConnectionStatus(draft, payload)
          })

          if (isNewDevice) {
            dispatch(devicesApi.util.invalidateTags(['Devices']))
          }
        }

        const handleDeviceModelChanged = (payload: DeviceModelChangedPayload) => {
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

    deleteOfflineDevice: builder.mutation<{ deviceId: string }, string>({
      query: (deviceId) => ({
        url: `/devices/${encodeURIComponent(deviceId)}`,
        method: 'DELETE',
      }),
      transformResponse: (response: ApiResponse<{ deviceId: string }>) => getResponseData(response),
      invalidatesTags: ['Devices'],
    }),

    deleteAllOfflineDevices: builder.mutation<{ deletedCount: number }, void>({
      query: () => ({
        url: '/devices/offline',
        method: 'DELETE',
      }),
      transformResponse: (response: ApiResponse<{ deletedCount: number }>) => getResponseData(response),
      invalidatesTags: ['Devices'],
    }),

    randomDeviceInfo: builder.mutation<DeviceModelWithRealtime, { deviceId: string; body: any }>({
      query: ({ deviceId, body }) => ({
        url: `/devices/${deviceId}/random`,
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: ApiResponse<DeviceModelWithRealtime>) => {
        return getResponseData(response)
      },
      invalidatesTags: (_result, _error, { deviceId }) => [
        'Devices',
        { type: 'DeviceConfig', id: deviceId },
      ],
    }),

    changeDeviceInfo: builder.mutation<
      any,
      {
        deviceId: string
        body: ChangeDeviceInfoPayload
      }
    >({
      query: ({ deviceId, body }) => ({
        url: `/devices/${deviceId}/change`,
        method: 'POST',
        data: body,
      }),
      transformResponse: (response: ApiResponse<any>) => {
        return getResponseData(response)
      },
      invalidatesTags: (_result, _error, { deviceId }) => [
        'Devices',
        { type: 'DeviceConfig', id: deviceId },
      ],
    }),

    getDeviceConfig: builder.query<DeviceConfigModel, string>({
      query: (deviceId) => ({
        url: `/devices/${deviceId}/config`,
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<DeviceConfigModel>) => {
        return getResponseData(response)
      },
      providesTags: (_result, _error, deviceId) => [{ type: 'DeviceConfig', id: deviceId }],
    }),

    saveDeviceConfig: builder.mutation<DeviceConfigModel, { deviceId: string; body: DeviceConfigModel }>({
      query: ({ deviceId, body }) => ({
        url: `/devices/${deviceId}/config`,
        method: 'PUT',
        data: body,
      }),
      transformResponse: (response: ApiResponse<DeviceConfigModel>) => {
        return getResponseData(response)
      },
      invalidatesTags: (_result, _error, { deviceId }) => [
        'Devices',
        { type: 'DeviceConfig', id: deviceId },
      ],
    }),

    runDeviceCommand: builder.mutation<
      { deviceId: string; output: string },
      { deviceId: string; command: string }
    >({
      query: ({ deviceId, command }) => ({
        url: `/devices/${encodeURIComponent(deviceId)}/command`,
        method: 'POST',
        data: { command },
      }),
      transformResponse: (response: ApiResponse<{ deviceId: string; output: string }>) => getResponseData(response),
      invalidatesTags: (_result, _error, { deviceId }) => [
        'Devices',
        { type: 'DeviceConfig', id: deviceId },
      ],
    }),

    openDeviceWallpaperPicker: builder.mutation<
      { deviceId: string; output: string },
      { deviceId: string }
    >({
      query: ({ deviceId }) => ({
        url: `/devices/${encodeURIComponent(deviceId)}/wallpaper`,
        method: 'POST',
      }),
      transformResponse: (response: ApiResponse<{ deviceId: string; output: string }>) => getResponseData(response),
    }),

    installDeviceApk: builder.mutation<
      { deviceId: string; fileName: string },
      { deviceId: string; file: File }
    >({
      query: ({ deviceId, file }) => {
        const body = new FormData()
        body.append('file', file)
        return {
          url: `/devices/${encodeURIComponent(deviceId)}/install-apk`,
          method: 'POST',
          data: body,
          headers: { 'Content-Type': 'multipart/form-data' },
        }
      },
      transformResponse: (response: ApiResponse<{ deviceId: string; fileName: string }>) => getResponseData(response),
      invalidatesTags: (_result, _error, { deviceId }) => ['Devices', { type: 'DeviceConfig', id: deviceId }],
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
  useOpenDeviceWallpaperPickerMutation,
  useInstallDeviceApkMutation,
  useDeleteOfflineDeviceMutation,
  useDeleteAllOfflineDevicesMutation,
} = devicesApi
