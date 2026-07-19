import { createApi } from '@reduxjs/toolkit/query/react'
import type { ApiResponse } from '@/types/apiResponse.type'
import type { ProviderConfig } from '@/types/config.type'
import { axiosBaseQuery } from '@/utils/baseQuery'

export const configApi = createApi({
  reducerPath: 'configApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/config' }),
  tagTypes: ['Config'],

  endpoints: (builder) => ({
    getConfig: builder.query<ProviderConfig, void>({
      query: () => ({
        url: '',
        method: 'GET',
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return response.data
      },

      providesTags: ['Config'],
    }),

    saveConfig: builder.mutation<ProviderConfig, ProviderConfig>({
      query: (data) => ({
        url: '',
        method: 'PUT',
        data,
      }),

      transformResponse: (response: ApiResponse<ProviderConfig>) => {
        return response.data
      },

      invalidatesTags: ['Config'],
    }),

  }),
})

export const { useGetConfigQuery, useSaveConfigMutation } = configApi
