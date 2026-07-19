import type { ReactNode } from 'react'
import { Layout } from 'antd'

const { Content: AntContent } = Layout

type ContentProps = {
  children?: ReactNode
}

export default function Content({ children }: ContentProps) {
  return <AntContent className="min-h-[calc(100vh-64px)] !bg-[var(--bg-base)] p-5">{children}</AntContent>
}
