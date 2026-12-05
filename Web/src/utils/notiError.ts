import { message } from 'antd'

type ApiError = {
  data?: {
    message?: string
  }
  message?: string
  error?: string
}

export const getErrorMessage = (error: unknown, fallback: string) => {
  const apiError = error as ApiError

  return apiError?.data?.message || apiError?.message || apiError?.error || fallback
}

export const notiError = (error: unknown, fallback = 'Đã xảy ra lỗi') => {
  return message.error(getErrorMessage(error, fallback))
}
