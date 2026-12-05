import type { BaseQueryFn } from '@reduxjs/toolkit/query'
import type { AxiosError, AxiosRequestConfig } from 'axios'
import { axiosInstance } from './axiosInstance'

type AxiosBaseQueryArgs = {
  url: string
  method?: AxiosRequestConfig['method']
  data?: AxiosRequestConfig['data']
  params?: AxiosRequestConfig['params']
  headers?: AxiosRequestConfig['headers']
}

type AxiosBaseQueryError = {
  status?: number
  data?: unknown
  message: string
}

export const axiosBaseQuery =
  ({ baseUrl }: { baseUrl: string } = { baseUrl: '' }): BaseQueryFn<AxiosBaseQueryArgs, unknown, AxiosBaseQueryError> =>
  async ({ url, method = 'GET', data, params, headers }) => {
    try {
      const result = await axiosInstance({
        url: baseUrl + url,
        method,
        data,
        params,
        headers,
      })

      return {
        data: result.data,
      }
    } catch (axiosError) {
      const error = axiosError as AxiosError<any>

      return {
        error: {
          status: error.response?.status,
          data: error.response?.data,
          message: error.response?.data?.message || error.message || 'Có lỗi xảy ra',
        },
      }
    }
  }
