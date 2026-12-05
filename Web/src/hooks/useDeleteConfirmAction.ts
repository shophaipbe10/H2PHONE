import { useContext } from 'react'
import { DeleteConfirmContext } from '@/Providers/deleteConfirmContext'

export const useDeleteConfirmAction = () => {
  const confirmDelete = useContext(DeleteConfirmContext)

  if (!confirmDelete) throw new Error('useDeleteConfirmAction must be used within MainLayout')

  return { confirmDelete }
}
