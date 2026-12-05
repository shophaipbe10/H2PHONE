'use client'

import ProviderList from '../ProviderList'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

export default function PhoneConfigTab({ onReorder }: { onReorder: (type: ProviderConfigTabKey) => void }) {
  return (
    <div className="flex flex-col gap-4">
      <ProviderList
        title="Danh sách nhà cung cấp số điện thoại / OTP"
        description="Mỗi nhà cung cấp có mã dịch vụ, API lấy số, API lấy OTP, số lần thử lại và điều kiện chuyển riêng."
        type="phone"
        onReorder={onReorder}
      />
    </div>
  )
}
