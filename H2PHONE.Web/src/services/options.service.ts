import { baseApi } from './baseApi'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import type { ApiResponse } from '@/types/apiResponse.type'
import { getResponseData } from '@/utils/apiResponse'
import type { ModemAutoRebootSettings, RegPhoneRunNowSettings, RegPhoneSettings } from '@/types/systemSettings.type'

export const optionsApi = baseApi.injectEndpoints({
  endpoints: (builder) => ({
    testModemLogin: builder.mutation<{ status: string; message: string }, { baseUrl: string; username: string; password: string }>({
      query: (data) => ({ url: '/options/modem-test-login', method: 'POST', data }),
      transformResponse: (response: ApiResponse<{ status: string; message: string }>) => getResponseData(response),
    }),
    rebootModem: builder.mutation<{ status: string; message: string }, void>({
      query: () => ({ url: '/options/modem-reboot', method: 'POST' }),
      transformResponse: (response: ApiResponse<{ status: string; message: string }>) => getResponseData(response),
    }),
    openAdbCmd: builder.mutation<boolean, void>({
      query: () => ({ url: '/options/open-adb-cmd', method: 'POST' }),
      transformResponse: (response: ApiResponse<boolean>) => getResponseData(response),
    }),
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

    getRegPhone: builder.query<RegPhoneSettings, void>({
      query: () => ({
        url: '/options/reg-phone',
        method: 'GET',
      }),
      transformResponse: (response: ApiResponse<RegPhoneSettings>) => getResponseData(response),
      providesTags: [{ type: 'Options', id: 'reg-phone' }],
    }),

    setRegPhone: builder.mutation<RegPhoneSettings, boolean>({
      query: (enabled) => ({
        url: '/options/reg-phone',
        method: 'PUT',
        data: { enabled },
      }),
      transformResponse: (response: ApiResponse<RegPhoneSettings>) => getResponseData(response),
      async onQueryStarted(enabled, { dispatch, queryFulfilled }) {
        const patch = dispatch(optionsApi.util.updateQueryData('getRegPhone', undefined, () => ({ enabled })))
        try {
          await queryFulfilled
        } catch {
          patch.undo()
        }
      },
      invalidatesTags: [{ type: 'Options', id: 'reg-phone' }],
    }),
    getRegPhoneRunNow: builder.query<RegPhoneRunNowSettings, void>({
      query: () => ({ url: '/options/reg-phone-run-now', method: 'GET' }),
      transformResponse: (response: ApiResponse<RegPhoneRunNowSettings>) => getResponseData(response),
      providesTags: [{ type: 'Options', id: 'reg-phone-run-now' }],
    }),
    setRegPhoneRunNow: builder.mutation<RegPhoneRunNowSettings, boolean>({
      query: (enabled) => ({ url: '/options/reg-phone-run-now', method: 'PUT', data: { enabled } }),
      transformResponse: (response: ApiResponse<RegPhoneRunNowSettings>) => getResponseData(response),
      invalidatesTags: [{ type: 'Options', id: 'reg-phone-run-now' }],
    }),
    registerRegPhoneRunNowDevices: builder.mutation<RegPhoneRunNowSettings, string[]>({
      query: (deviceIds) => ({
        url: '/options/reg-phone-run-now/devices',
        method: 'PUT',
        data: { deviceIds },
      }),
      transformResponse: (response: ApiResponse<RegPhoneRunNowSettings>) => getResponseData(response),
      invalidatesTags: [{ type: 'Options', id: 'reg-phone-run-now' }],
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
  useTestModemLoginMutation,
  useRebootModemMutation,
  useOpenAdbCmdMutation,
  useGetCountriesQuery,
  useGetCarriersQuery,
  useGetModemAutoRebootQuery,
  useSetModemAutoRebootMutation,
  useGetRegPhoneQuery,
  useSetRegPhoneMutation,
  useGetRegPhoneRunNowQuery,
  useSetRegPhoneRunNowMutation,
  useRegisterRegPhoneRunNowDevicesMutation,
} = optionsApi
