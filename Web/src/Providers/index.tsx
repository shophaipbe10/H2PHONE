import type { ReactNode } from 'react'
import ReduxProvider from './ReduxProvider'

export function Providers({ children }: { children: ReactNode }) {
  return <ReduxProvider>{children}</ReduxProvider>
}
