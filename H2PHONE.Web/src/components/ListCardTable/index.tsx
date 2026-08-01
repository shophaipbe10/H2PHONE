import { Checkbox, Empty, Spin } from 'antd'
import type { ColumnType } from 'antd/es/table'
import { type Key, type ReactNode, useMemo, useState } from 'react'
import { TiArrowSortedDown } from 'react-icons/ti'
import GradientButton from '@/components/GradientButton'

export type ListCardColumn<RecordType> = ColumnType<RecordType> & {
  mobile?: {
    visible?: boolean
    className?: string
  }
}

type ListCardTableProps<RecordType extends object> = {
  columns: ListCardColumn<RecordType>[]
  dataSource: RecordType[]
  rowKey: string | ((record: RecordType) => Key)
  loading?: boolean
  emptyText?: ReactNode
  selectedRowKeys?: Key[]
  onSelectedRowKeysChange?: (keys: Key[]) => void
}

function getRecordValue<RecordType>(record: RecordType, dataIndex: ColumnType<RecordType>['dataIndex']) {
  const path = dataIndex as unknown

  if (Array.isArray(path)) {
    return path.reduce<unknown>((value, key) => {
      if (value === null || value === undefined || typeof value !== 'object') {
        return undefined
      }

      return (value as Record<PropertyKey, unknown>)[key as PropertyKey]
    }, record)
  }

  if (typeof path !== 'string' && typeof path !== 'number' && typeof path !== 'symbol') {
    return undefined
  }

  return (record as Record<PropertyKey, unknown>)[path]
}

function getColumnKey<RecordType>(column: ListCardColumn<RecordType>, index: number) {
  if (column.key !== undefined) {
    return String(column.key)
  }

  if (Array.isArray(column.dataIndex)) {
    return column.dataIndex.join('.')
  }

  return column.dataIndex !== undefined ? String(column.dataIndex) : String(index)
}

function isActionsColumn<RecordType>(column: ListCardColumn<RecordType>) {
  return String(column.key) === 'actions'
}

function renderColumnValue<RecordType extends object>(column: ListCardColumn<RecordType>, record: RecordType, index: number) {
  const value = getRecordValue(record, column.dataIndex)
  const rendered = column.render?.(value, record, index) ?? (value as ReactNode)

  if (rendered && typeof rendered === 'object' && 'children' in rendered && !('type' in rendered)) {
    return rendered.children as ReactNode
  }

  return (rendered as ReactNode) ?? '--'
}

export default function ListCardTable<RecordType extends object>({
  columns,
  dataSource,
  rowKey,
  loading = false,
  emptyText = 'Chưa có dữ liệu',
  selectedRowKeys,
  onSelectedRowKeysChange,
}: ListCardTableProps<RecordType>) {
  const [expandedRows, setExpandedRows] = useState<Set<Key>>(new Set())

  const visibleColumns = useMemo(() => columns.filter((column) => column.mobile?.visible), [columns])
  const hiddenColumns = useMemo(() => columns.filter((column) => !column.mobile?.visible), [columns])

  const resolveRowKey = (record: RecordType) => {
    if (typeof rowKey === 'function') {
      return rowKey(record)
    }

    return (record as Record<string, unknown>)[rowKey] as Key
  }

  const toggleExpanded = (key: Key) => {
    setExpandedRows((current) => {
      const next = new Set(current)

      if (next.has(key)) {
        next.delete(key)
      } else {
        next.add(key)
      }

      return next
    })
  }

  const selectedKeys = useMemo(() => new Set(selectedRowKeys ?? []), [selectedRowKeys])
  const selectionEnabled = !!onSelectedRowKeysChange

  const toggleSelected = (key: Key) => {
    const next = new Set(selectedKeys)

    if (next.has(key)) next.delete(key)
    else next.add(key)

    onSelectedRowKeysChange?.([...next])
  }

  return (
    <div className="flex flex-col gap-3 md:hidden">
      {loading ? (
        <div className="flex min-h-40 items-center justify-center rounded-2xl border border-[#AAD6FF] bg-white">
          <Spin />
        </div>
      ) : dataSource.length === 0 ? (
        <div className="rounded-2xl border border-[#AAD6FF] bg-white p-8">
          <Empty description={emptyText} />
        </div>
      ) : (
        dataSource.map((record, recordIndex) => {
          const key = resolveRowKey(record)
          const isExpanded = expandedRows.has(key)

          return (
            <article key={key} className="rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              {selectionEnabled && (
                <div className="mb-3 border-b border-[#AAD6FF] pb-3">
                  <Checkbox checked={selectedKeys.has(key)} onChange={() => toggleSelected(key)}>
                    Chọn thiết bị này
                  </Checkbox>
                </div>
              )}
              <div className="grid grid-cols-1 gap-3 min-[420px]:grid-cols-2">
                {visibleColumns.map((column, columnIndex) => {
                  const isActions = isActionsColumn(column)

                  return (
                    <div
                      key={getColumnKey(column, columnIndex)}
                      className={[column.mobile?.className, isActions ? 'col-span-full border-t border-[#AAD6FF] pt-3' : '']
                        .filter(Boolean)
                        .join(' ')}
                    >
                      {!isActions && (
                        <div className="mb-1 text-sm font-medium text-[var(--text-tertiary)]">{column.title as ReactNode}</div>
                      )}

                      <div className="break-words text-sm text-[var(--text-secondary)]">
                        {renderColumnValue(column, record, recordIndex)}
                      </div>
                    </div>
                  )
                })}
              </div>

              {hiddenColumns.length > 0 && (
                <div className={`mt-3 border-t border-[#AAD6FF] pt-3 `}>
                  <GradientButton
                    variant="neutral"
                    size="sm"
                    className="w-full border border-[#AAD6FF]"
                    icon={<TiArrowSortedDown className={`text-lg transition-transform ${isExpanded ? 'rotate-180' : ''}`} />}
                    onClick={() => toggleExpanded(key)}
                    aria-expanded={isExpanded}
                    style={{
                      color: 'var(--theme-primary)',
                    }}
                  >
                    {isExpanded ? 'Thu gọn' : `Xem thêm (${hiddenColumns.length})`}
                  </GradientButton>
                </div>
              )}

              {isExpanded && hiddenColumns.length > 0 && (
                <div className="mt-3 grid grid-cols-1 gap-3 min-[420px]:grid-cols-2">
                  {hiddenColumns.map((column, columnIndex) => {
                    const isActions = isActionsColumn(column)

                    return (
                      <div
                        key={getColumnKey(column, columnIndex)}
                        className={[column.mobile?.className, isActions ? 'col-span-full border-t border-[#AAD6FF] pt-3' : '']
                          .filter(Boolean)
                          .join(' ')}
                      >
                        {!isActions && (
                          <div className="mb-1 text-sm font-medium text-[var(--text-tertiary)]">{column.title as ReactNode}</div>
                        )}

                        <div className="break-words text-sm text-[var(--text-secondary)]">
                          {renderColumnValue(column, record, recordIndex)}
                        </div>
                      </div>
                    )
                  })}
                </div>
              )}
            </article>
          )
        })
      )}
    </div>
  )
}
