'use client'

import ProviderList from '../ProviderList'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

export default function PhoneConfigTab({ onReorder }: { onReorder: (type: ProviderConfigTabKey) => void }) {
  return (
    <div className="flex flex-col gap-4">
      <ProviderList
        title="Danh sách nhà cung cấp Phone / OTP"
        description="Mỗi provider Phone/OTP có service code, API lấy số, API lấy OTP, retry và điều kiện đổi provider riêng."
        type="phone"
        onReorder={onReorder}
      />
    </div>
  )
}
