'use client'

import ProviderList from '../ProviderList'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

export default function ProxyConfigTab({ onReorder }: { onReorder: (type: ProviderConfigTabKey) => void }) {
  return (
    <ProviderList
      title="Danh sách nhà cung cấp Proxy"
      description="Gán một thiết bị cho mỗi API key. Khi provider lỗi, hệ thống tự tìm key của cùng thiết bị ở provider tiếp theo."
      type="proxy"
      onReorder={onReorder}
    />
  )
}
