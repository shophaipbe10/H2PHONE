import { createApi } from '@reduxjs/toolkit/query/react'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { axiosBaseQuery } from '@/utils/baseQuery'

export const providerConfigApi = createApi({
  reducerPath: 'providerConfigApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/provider-config' }),
  tagTypes: ['ProviderConfig'],

  endpoints: (builder) => ({
    getProviderConfig: builder.query<ProviderConfig, void>({
      query: () => ({
        url: '',
        method: 'GET',
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return response.data
      },

      providesTags: ['ProviderConfig'],
    }),

    saveProviderConfig: builder.mutation<ProviderConfig, ProviderConfig>({
      query: (data) => ({
        url: '',
        method: 'PUT',
        data,
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return response.data
      },

      invalidatesTags: ['ProviderConfig'],
    }),

  }),
})

export const {
  useGetProviderConfigQuery,
  useSaveProviderConfigMutation,
} = providerConfigApi
