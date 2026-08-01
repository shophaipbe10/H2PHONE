import { baseApi } from './baseApi'
import type { LinkQuotaDailyStatistics } from '@/types/linkQuota.type'

export const linkQuotaApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getLinkQuotaStatistics: builder.query<
      LinkQuotaDailyStatistics,
      { date: string; mode: 'all' | 'auto' | 'manual'; runType: 'reg' | 'no_reg' }
    >({
      query: ({ date, mode, runType }) => ({
        url: '/link-quota',
        method: 'GET',
        params: { date, mode, runType },
      }),
      providesTags: ['LinkQuota'],
    }),
  }),
})

export const { useGetLinkQuotaStatisticsQuery } = linkQuotaApi
