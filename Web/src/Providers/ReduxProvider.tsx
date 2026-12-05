import { store } from '@/redux/store'
import type { ReactNode } from 'react'
import { Provider } from 'react-redux'

export default function ReduxProvider({ children }: { children: ReactNode }) {
  return <Provider store={store}>{children}</Provider>
}
