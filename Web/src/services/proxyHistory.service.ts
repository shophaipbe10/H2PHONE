import { baseApi } from './baseApi'
import type { ProxyHistoryEntry } from '@/types/proxyHistory.type'

export const proxyHistoryApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getProxyHistory: builder.query<ProxyHistoryEntry[], string>({
      query: (date) => ({ url: '/proxy-history', params: { date } }),
      keepUnusedDataFor: 0,
      providesTags: ['ProxyHistory'],
    }),
    retryProxyGeo: builder.mutation<void, string>({
      query: (date) => ({ url: '/proxy-history/retry-geo', method: 'POST', params: { date } }),
      invalidatesTags: ['ProxyHistory'],
    }),
  }),
})

export const { useGetProxyHistoryQuery, useRetryProxyGeoMutation } = proxyHistoryApi
