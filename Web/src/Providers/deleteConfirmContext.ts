import { createContext } from 'react'
import type { ConfirmDelete } from '@/types/deleteConfirm.type'

export const DeleteConfirmContext = createContext<ConfirmDelete | null>(null)
