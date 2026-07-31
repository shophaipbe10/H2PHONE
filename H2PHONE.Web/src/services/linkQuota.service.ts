import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'

export type LinkQuotaSavedData = {
  data: string
  account: string
  password: string
  deviceId: string
  saveMode: 'auto' | 'manual'
  createdAt: string
}

export type LinkQuotaStatistics = {
  url: string
  target: number
  completed: number
  reserved: number
  remaining: number
  savedData: LinkQuotaSavedData[]
}

export type LinkQuotaDailyStatistics = {
  date: string
  totalLinks: number
  totalTarget: number
  totalCompleted: number
  totalReserved: number
  totalRemaining: number
  links: LinkQuotaStatistics[]
}

export const linkQuotaApi = createApi({
  reducerPath: 'linkQuotaApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/link-quota' }),
  endpoints: (builder) => ({
    getLinkQuotaStatistics: builder.query<LinkQuotaDailyStatistics, { date: string; mode: 'all' | 'auto' | 'manual' }>({
      query: ({ date, mode }) => ({
        url: '',
        method: 'GET',
        params: { date, mode },
      }),
    }),
  }),
})

export const { useGetLinkQuotaStatisticsQuery } = linkQuotaApi
