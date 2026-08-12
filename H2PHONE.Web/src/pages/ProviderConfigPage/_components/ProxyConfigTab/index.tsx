'use client'

import ProviderList from '../ProviderList'

export default function ProxyConfigTab() {
  return (
    <ProviderList
      title="Danh sách nhà cung cấp Proxy"
      description="Gán một thiết bị cho mỗi API key. Khi provider lỗi, hệ thống tự tìm key của cùng thiết bị ở provider tiếp theo."
      type="proxy"
    />
  )
}
