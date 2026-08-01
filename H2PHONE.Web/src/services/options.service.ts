import { baseApi } from './baseApi'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import type { ApiResponse } from '@/types/apiResponse.type'
import { getResponseData } from '@/utils/apiResponse'

export const optionsApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getCountries: builder.query<CountryOption[], void>({
      query: () => ({
        url: '/options/countries',
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<CountryOption[]>) => {
        return getResponseData(response) || []
      },
      providesTags: ['Options'],
    }),

    getCarriers: builder.query<CarrierOption[], string | undefined>({
      query: (countryCode) => ({
        url: '/options/carriers',
        method: 'GET',
        params: {
          countryCode,
        },
      }),
      transformResponse: (response: ApiResponse<CarrierOption[]>) => {
        return getResponseData(response) || []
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
