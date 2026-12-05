import { Empty, Table } from 'antd'
import ListCardTable, { type ListCardColumn } from '@/components/ListCardTable'
import TablePagination from '@/components/TablePagination'
import WrapTable from '@/components/WrapTable'
import { useClientPagination } from '@/hooks/useClientPagination'
import { useMediaQuery } from '@/hooks/useMediaQuery'
import type { LinkQuotaSavedData } from '@/types/linkQuota.type'

type LinkQuotaSavedDataTableProps = {
  columns: ListCardColumn<LinkQuotaSavedData>[]
  dataSource: LinkQuotaSavedData[]
}

const getRowKey = (record: LinkQuotaSavedData) => `${record.data}:${record.deviceId}:${record.account}:${record.createdAt}`

export default function LinkQuotaSavedDataTable({ columns, dataSource }: LinkQuotaSavedDataTableProps) {
  const isDesktop = useMediaQuery('(min-width: 768px)')
  const { currentPage, pageSize, pageData, showPagination, handlePageChange } = useClientPagination(dataSource)
  const emptyText = 'Liên kết chưa có dữ liệu đã lưu'
  const pagination = showPagination && (
    <TablePagination
      current={currentPage}
      pageSize={pageSize}
      total={dataSource.length}
      className={isDesktop ? '' : 'mt-3 rounded-2xl !border-t-0 !bg-white !px-4'}
      onChange={handlePageChange}
    />
  )

  if (!isDesktop) {
    return (
      <>
        <ListCardTable
          rowKey={getRowKey}
          columns={columns}
          dataSource={pageData}
          emptyText={emptyText}
        />
        {pagination}
      </>
    )
  }

  return (
    <WrapTable variant="embedded">
      <Table<LinkQuotaSavedData>
        className="app-table link-quota-data-table"
        rowKey={getRowKey}
        columns={columns}
        dataSource={pageData}
        pagination={false}
        scroll={{ x: 1240, y: 600 }}
        locale={{ emptyText: <Empty description={emptyText} /> }}
      />
      {pagination}
    </WrapTable>
  )
}
