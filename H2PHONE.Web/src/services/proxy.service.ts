import { baseApi } from './baseApi'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { ProxyDeviceConfig } from '@/types/proxy.type'
import { getResponseData } from '@/utils/apiResponse'

export const proxyApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getProxyDeviceConfigs: builder.query<ProxyDeviceConfig[], void>({
      query: () => ({
        url: '/proxy',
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
        url: '/proxy',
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
        url: `/proxy/${id}`,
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
