import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'

export type LinkQuotaSavedData = {
  data: string
  account: string
  password: string
  deviceId: string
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
    getLinkQuotaStatistics: builder.query<LinkQuotaDailyStatistics, string>({
      query: (date) => ({
        url: '',
        method: 'GET',
        params: { date },
      }),
    }),
  }),
})

export const { useGetLinkQuotaStatisticsQuery } = linkQuotaApi
