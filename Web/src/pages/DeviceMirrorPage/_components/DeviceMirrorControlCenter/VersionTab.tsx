import { IMAGES } from '@/constants/IMAGES'

export default function VersionTab() {
  return (
    <div className="py-4">
      <div className="overflow-hidden rounded-xl border border-[#AAD6FF] bg-white">
        <div className="flex items-center gap-3 bg-[#EFF6FF] p-4">
          <img src={IMAGES.logo} alt="H2 PHONE" className="h-14 w-14 rounded-xl object-cover" />
          <div className="min-w-0 flex-1">
            <div className="font-bold text-blue-600">H2 PHONE</div>
            <div className="mt-0.5 text-xs text-slate-500">Phiên bản đang sử dụng</div>
          </div>
          <span className="rounded-full bg-blue-600 px-3 py-1 text-xs font-semibold text-white">v1.0.0</span>
        </div>
        <div className="space-y-3 p-4 text-sm">
          <InfoRow label="Gói phiên bản" value="Tiêu chuẩn" />
          <InfoRow label="Trạng thái" value="Đang hoạt động" success />
          <InfoRow label="Cập nhật gần nhất" value="Phiên bản mới nhất" last />
        </div>
      </div>
    </div>
  )
}

function InfoRow({ label, value, success = false, last = false }: { label: string; value: string; success?: boolean; last?: boolean }) {
  return (
    <div className={`flex items-center justify-between ${last ? '' : 'border-b border-slate-100 pb-3'}`}>
      <span className="text-slate-500">{label}</span>
      <span className={success ? 'rounded-full bg-green-50 px-2.5 py-1 text-xs font-semibold text-green-600' : 'font-semibold text-slate-700'}>{value}</span>
    </div>
  )
}
