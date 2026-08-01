import { DownOutlined } from '@ant-design/icons'
import { Dropdown, Pagination } from 'antd'
import './index.css'

type TablePaginationProps = {
  current: number
  pageSize: number
  total: number
  pageSizeOptions?: number[]
  onChange: (page: number, pageSize: number) => void
  className?: string
}

export default function TablePagination({
  current,
  pageSize,
  total,
  pageSizeOptions = [10, 20, 50, 100],
  onChange,
  className = '',
}: TablePaginationProps) {
  const currentCount = Math.min(pageSize, Math.max(0, total - (current - 1) * pageSize))

  return (
    <div className={`table-pagination flex flex-col gap-4 border-t border-[#AAD6FF] bg-white px-4 py-4 md:flex-row md:items-center md:justify-between ${className}`}>
      <div className="text-sm font-semibold text-[var(--text-primary)]">
        Hiển thị {currentCount} trên tổng {total}
      </div>

      <div className="flex flex-wrap items-center gap-3">
        <Dropdown
          trigger={['click']}
          menu={{
            selectedKeys: [String(pageSize)],
            items: pageSizeOptions.map((size) => ({ key: String(size), label: `${size} dòng / trang` })),
            onClick: ({ key }) => onChange(1, Number(key)),
          }}
        >
          <button
            type="button"
            className="inline-flex h-10 min-w-[72px] items-center justify-center gap-2 rounded-full border border-[#A3CCFF] bg-white px-4 text-sm font-medium text-[var(--text-secondary)] transition hover:border-[#2350DB] hover:text-[#2350DB]"
          >
            {pageSize}
            <DownOutlined className="text-[10px]" />
          </button>
        </Dropdown>

        <Pagination
          responsive
          current={current}
          pageSize={pageSize}
          total={total}
          showSizeChanger={false}
          showLessItems
          onChange={(nextPage) => onChange(nextPage, pageSize)}
        />
      </div>
    </div>
  )
}
