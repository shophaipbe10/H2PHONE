import { createApi } from '@reduxjs/toolkit/query/react'
import { axiosBaseQuery } from '@/utils/baseQuery'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import type { ApiResponse } from '@/types/apiResponse.type'

export const optionsApi = createApi({
  reducerPath: 'optionsApi',
  baseQuery: axiosBaseQuery({ baseUrl: '/api/options' }),
  tagTypes: ['Options'],
  endpoints: (builder) => ({
    getCountries: builder.query<CountryOption[], void>({
      query: () => ({
        url: '/countries',
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<CountryOption[]>) => {
        return response.data || []
      },
      providesTags: ['Options'],
    }),

    getCarriers: builder.query<CarrierOption[], string | undefined>({
      query: (countryCode) => ({
        url: '/carriers',
        method: 'GET',
        params: {
          countryCode,
        },
      }),
      transformResponse: (response: ApiResponse<CarrierOption[]>) => {
        return response.data || []
      },
      providesTags: (_result, _error, countryCode) => [
        {
          type: 'Options',
          id: `carriers-${countryCode || 'all'}`,
        },
      ],
    }),
  }),
})

export const { useGetCountriesQuery, useGetCarriersQuery } = optionsApi
