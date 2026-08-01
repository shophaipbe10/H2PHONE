import { useCallback, useMemo, useState } from 'react'
import type { DeleteConfirmOptions } from '@/types/deleteConfirm.type'
import { notiError } from '@/utils/notiError'

export const useDeleteConfirm = () => {
  const [options, setOptions] = useState<DeleteConfirmOptions | null>(null)
  const [loading, setLoading] = useState(false)

  const confirmDelete = useCallback((nextOptions: DeleteConfirmOptions) => {
    setOptions(nextOptions)
  }, [])

  const closeDeleteConfirm = useCallback(() => {
    if (!loading) setOptions(null)
  }, [loading])

  const handleConfirmDelete = useCallback(async () => {
    if (!options || loading) return

    setLoading(true)
    try {
      const shouldClose = await options.onConfirm()
      if (shouldClose !== false) setOptions(null)
    } catch (error) {
      notiError(error, 'Xoá thất bại')
    } finally {
      setLoading(false)
    }
  }, [loading, options])

  const deleteConfirmModalProps = useMemo(
    () => ({
      open: Boolean(options),
      title: options?.title,
      description: options?.description ?? '',
      confirmText: options?.confirmText,
      loading,
      onCancel: closeDeleteConfirm,
      onConfirm: handleConfirmDelete,
    }),
    [closeDeleteConfirm, handleConfirmDelete, loading, options],
  )

  return { confirmDelete, deleteConfirmModalProps }
}
