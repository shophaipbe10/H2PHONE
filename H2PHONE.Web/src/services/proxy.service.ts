import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { ProxyDeviceConfig } from '@/types/proxy.type'

const getResponseData = <T>(response: ApiResponse<T> | T): T => {
  if (response && typeof response === 'object' && 'data' in response && (response as ApiResponse<T>).data !== undefined) {
    return (response as ApiResponse<T>).data as T
  }

  return response as T
}

export const proxyApi = createApi({
  reducerPath: 'proxyApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/proxy' }),
  tagTypes: ['ProxyDeviceConfigs'],
  endpoints: (builder) => ({
    getProxyDeviceConfigs: builder.query<ProxyDeviceConfig[], void>({
      query: () => ({
        url: '',
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<ProxyDeviceConfig[]> | ProxyDeviceConfig[]) => {
        const data = getResponseData(response)
        return Array.isArray(data) ? data : []
      },
      providesTags: ['ProxyDeviceConfigs'],
    }),

    saveProxyDeviceConfig: builder.mutation<ProxyDeviceConfig, ProxyDeviceConfig>({
      query: (data) => ({
        url: '',
        method: 'POST',
        data,
      }),
      transformResponse: (response: ApiResponse<ProxyDeviceConfig> | ProxyDeviceConfig) => {
        return getResponseData(response)
      },
      invalidatesTags: ['ProxyDeviceConfigs'],
    }),

    deleteProxyDeviceConfig: builder.mutation<void, string>({
      query: (id) => ({
        url: `/${id}`,
        method: 'DELETE',
      }),
      transformResponse: (response: ApiResponse<{ success?: boolean }> | { success?: boolean } | void) => {
        if (response && typeof response === 'object' && 'success' in response) {
          return undefined
        }

        return undefined
      },
      invalidatesTags: ['ProxyDeviceConfigs'],
    }),
  }),
})

export const {
  useGetProxyDeviceConfigsQuery,
  useSaveProxyDeviceConfigMutation,
  useDeleteProxyDeviceConfigMutation,
} = proxyApi
