'use client'

import ProviderList from '../ProviderList'

export default function ProxyConfigTab() {
  return (
    <ProviderList
      title="Danh sách nhà cung cấp Proxy"
      description="Quản lý provider, danh sách API key và API lấy proxy. Việc gán provider theo thiết bị được quản lý tại page Proxy."
      type="proxy"
    />
  )
}
