import { baseApi } from './baseApi'
import type { LinkQuotaDailyStatistics, LinkQuotaStatistics } from '@/types/linkQuota.type'

export const linkQuotaApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getLinkQuotaStatistics: builder.query<
      LinkQuotaDailyStatistics,
      { date: string; mode: 'all' | 'auto' | 'manual'; runType: 'reg' | 'no_reg' | 'login' }
    >({
      query: ({ date, mode, runType }) => ({
        url: '/link-quota',
        method: 'GET',
        params: { date, mode, runType },
      }),
      providesTags: ['LinkQuota'],
    }),
    updateLinkQuotaTarget: builder.mutation<
      LinkQuotaStatistics | LinkQuotaDailyStatistics,
      { date: string; runType: 'reg' | 'no_reg' | 'login'; url: string; target: number }
    >({
      query: (body) => ({
        url: '/link-quota/target',
        method: 'PUT',
        data: body,
      }),
      invalidatesTags: ['LinkQuota'],
    }),
  }),
})

export const { useGetLinkQuotaStatisticsQuery, useUpdateLinkQuotaTargetMutation } = linkQuotaApi
