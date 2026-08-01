import type { ApiResponse } from '@/types/apiResponse.type'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { baseApi } from './baseApi'
import { getResponseData } from '@/utils/apiResponse'

export const providerConfigApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getProviderConfig: builder.query<ProviderConfig, void>({
      query: () => ({
        url: '/provider-config',
        method: 'GET',
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return getResponseData(response)
      },

      providesTags: ['ProviderConfig'],
    }),

    saveProviderConfig: builder.mutation<ProviderConfig, ProviderConfig>({
      query: (data) => ({
        url: '/provider-config',
        method: 'PUT',
        data,
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return getResponseData(response)
      },

      invalidatesTags: ['ProviderConfig'],
    }),

  }),
})

export const {
  useGetProviderConfigQuery,
  useSaveProviderConfigMutation,
} = providerConfigApi
