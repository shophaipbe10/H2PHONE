import type { ReactNode } from 'react'
import { Layout } from 'antd'

const { Content: AntContent } = Layout

type ContentProps = {
  children?: ReactNode
}

export default function Content({ children }: ContentProps) {
  return <AntContent className="min-h-[calc(100vh-64px)] min-w-0 !bg-[var(--bg-base)] p-3 sm:p-4 lg:p-5">{children}</AntContent>
}
