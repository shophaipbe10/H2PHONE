'use client'

import ProviderList from '../ProviderList'

export default function GmailConfigTab() {
  return (
    <div className="flex flex-col gap-4">
      <ProviderList
        title="Danh sách nhà cung cấp Gmail"
        description="Mỗi provider Gmail có API key, retry và điều kiện đổi provider riêng. Key vẫn dùng chung cho toàn batch."
        type="gmail"
      />
    </div>
  )
}
