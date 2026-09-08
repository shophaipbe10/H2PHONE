import { baseApi } from './baseApi'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import type { ApiResponse } from '@/types/apiResponse.type'
import { getResponseData } from '@/utils/apiResponse'
import type { ModemAutoRebootSettings } from '@/types/systemSettings.type'

export const optionsApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    getModemAutoReboot: builder.query<ModemAutoRebootSettings, void>({
      query: () => ({
        url: '/options/modem-auto-reboot',
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<ModemAutoRebootSettings>) => getResponseData(response),
      providesTags: [{ type: 'Options', id: 'modem-auto-reboot' }],
    }),

    setModemAutoReboot: builder.mutation<ModemAutoRebootSettings, boolean>({
      query: (enabled) => ({
        url: '/options/modem-auto-reboot',
        method: 'PUT',
        data: { enabled },
      }),
      transformResponse: (response: ApiResponse<ModemAutoRebootSettings>) => getResponseData(response),
      async onQueryStarted(enabled, { dispatch, queryFulfilled }) {
        const patch = dispatch(optionsApi.util.updateQueryData('getModemAutoReboot', undefined, () => ({ enabled })))
        try {
          await queryFulfilled
        } catch {
          patch.undo()
        }
      },
      invalidatesTags: [{ type: 'Options', id: 'modem-auto-reboot' }],
    }),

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

export const {
  useGetCountriesQuery,
  useGetCarriersQuery,
  useGetModemAutoRebootQuery,
  useSetModemAutoRebootMutation,
} = optionsApi
