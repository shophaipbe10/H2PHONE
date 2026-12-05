import type { ApiResponse } from '@/types/apiResponse.type'

export const getResponseData = <T>(response: ApiResponse<T> | T): T => {
  if (response && typeof response === 'object' && 'data' in response && (response as ApiResponse<T>).data !== undefined) {
    return (response as ApiResponse<T>).data as T
  }

  return response as T
}
