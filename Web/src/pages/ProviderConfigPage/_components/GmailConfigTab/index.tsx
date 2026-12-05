'use client'

import ProviderList from '../ProviderList'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

export default function GmailConfigTab({ onReorder }: { onReorder: (type: ProviderConfigTabKey) => void }) {
  return (
    <div className="flex flex-col gap-4">
      <ProviderList
        title="Danh sách nhà cung cấp Gmail"
        description="Mỗi nhà cung cấp Gmail có khóa API, số lần thử lại và điều kiện chuyển riêng. Khóa được dùng chung cho cả lượt chạy."
        type="gmail"
        onReorder={onReorder}
      />
    </div>
  )
}
