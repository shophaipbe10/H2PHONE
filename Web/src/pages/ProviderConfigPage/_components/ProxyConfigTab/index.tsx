'use client'

import ProviderList from '../ProviderList'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

export default function ProxyConfigTab({ onReorder }: { onReorder: (type: ProviderConfigTabKey) => void }) {
  return (
    <ProviderList
      title="Danh sách nhà cung cấp Proxy"
      description="Gán một thiết bị cho mỗi khóa API. Khi nhà cung cấp lỗi, hệ thống tự tìm khóa của cùng thiết bị ở nhà cung cấp tiếp theo."
      type="proxy"
      onReorder={onReorder}
    />
  )
}
