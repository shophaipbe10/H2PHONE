import { baseApi } from './baseApi'
import type { ConnectIosPayload, IosConnection, IosUsbDevice } from '@/types/ios.type'
import { getResponseData } from '@/utils/apiResponse'

export const iosApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getIosUsbDevices: builder.query<IosUsbDevice[], void>({
      query: () => ({ url: '/ios/usb' }),
      transformResponse: getResponseData<IosUsbDevice[]>,
      providesTags: ['IosDevices'],
    }),
    getIosConnections: builder.query<IosConnection[], void>({
      query: () => ({ url: '/ios/connections' }),
      transformResponse: getResponseData<IosConnection[]>,
      providesTags: ['IosConnections'],
    }),
    connectIos: builder.mutation<IosConnection, ConnectIosPayload>({
      query: (body) => ({ url: '/ios/connections', method: 'POST', data: body }),
      transformResponse: getResponseData<IosConnection>,
      invalidatesTags: ['IosConnections'],
    }),
    scanIosWifi: builder.mutation<IosConnection[], void>({
      query: () => ({ url: '/ios/scan-wifi', method: 'POST' }),
      transformResponse: getResponseData<IosConnection[]>,
      invalidatesTags: ['IosConnections'],
    }),
    disconnectIos: builder.mutation<{ id: string }, string>({
      query: (id) => ({ url: `/ios/connections/${id}`, method: 'DELETE' }),
      transformResponse: getResponseData<{ id: string }>,
      invalidatesTags: ['IosConnections'],
    }),
    callIos: builder.mutation<unknown, { id: string; method: string; params?: unknown }>({
      query: ({ id, method, params = {} }) => ({ url: `/ios/connections/${id}/rpc`, method: 'POST', data: { method, params } }),
    }),
  }),
})

export const {
  useGetIosUsbDevicesQuery,
  useGetIosConnectionsQuery,
  useConnectIosMutation,
  useScanIosWifiMutation,
  useDisconnectIosMutation,
  useCallIosMutation,
} = iosApi
