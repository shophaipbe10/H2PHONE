import { useCallback, useMemo, useState } from 'react'

export const useClientPagination = <T,>(data: T[], defaultPageSize = 20) => {
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(defaultPageSize)
  const maxPage = Math.max(1, Math.ceil(data.length / pageSize))
  const currentPage = Math.min(page, maxPage)
  const pageData = useMemo(
    () => data.slice((currentPage - 1) * pageSize, currentPage * pageSize),
    [currentPage, data, pageSize],
  )

  const handlePageChange = useCallback(
    (nextPage: number, nextPageSize: number) => {
      setPage(nextPageSize === pageSize ? nextPage : 1)
      setPageSize(nextPageSize)
    },
    [pageSize],
  )

  return {
    currentPage,
    pageSize,
    pageData,
    showPagination: data.length > defaultPageSize,
    handlePageChange,
  }
}
