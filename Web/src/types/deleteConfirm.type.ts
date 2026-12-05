import type { ReactNode } from 'react'

export type DeleteConfirmOptions = {
  title?: string
  description: ReactNode
  confirmText?: string
  onConfirm: () => boolean | void | Promise<boolean | void>
}

export type ConfirmDelete = (options: DeleteConfirmOptions) => void
