import { useMemo, useState } from 'react'
import dayjs from 'dayjs'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty, Form, Table } from 'antd'
import ActionButton from '@/components/ActionButton'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import PageSectionHeader from '@/components/PageSectionHeader'
import PageSkeleton from '@/components/PageSkeleton'
import StatisticCard from '@/components/StatisticCard'
import ListCardTable, { type ListCardColumn } from '@/components/ListCardTable'
import WrapTable from '@/components/WrapTable'
import TablePagination from '@/components/TablePagination'
import { useClientPagination } from '@/hooks/useClientPagination'
import { useGetProxyHistoryQuery, useRetryProxyGeoMutation } from '@/services/proxyHistory.service'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'
import type { ProxyHistoryEntry } from '@/types/proxyHistory.type'
import { formatDate } from '@/utils/formatDate'
import './statistics.css'

type ProxyRow = ProxyHistoryEntry & { key: string }

function getProvinceName(entry: ProxyHistoryEntry): string {
  const parts = entry.city
    .split(',')
    .map((part) => part.trim())
    .filter(Boolean)
  const province = entry.region.trim() || (parts.length >= 2 ? parts[1] : parts[0]) || ''
  return province && !/^(viet\s*nam|vietnam|vn)$/i.test(province) ? province : 'Chưa xác định'
}

function getIpRange(host: string): string {
  const octets = host.trim().split('.')
  if (octets.length !== 4 || octets.some((octet) => !/^\d{1,3}$/.test(octet) || Number(octet) > 255))
    return 'Chưa xác định'
  return `${Number(octets[0])}.`
}

export default function ProxyStatisticsPage() {
  const [selectedDate, setSelectedDate] = useState(() => dayjs().format('YYYY-MM-DD'))
  const [selectedProvider, setSelectedProvider] = useState('all')
  const [providerForm] = Form.useForm()
  const { data = [], isLoading, isFetching, isError, refetch } = useGetProxyHistoryQuery(selectedDate, { pollingInterval: 5000 })
  const { data: providerConfig } = useGetProviderConfigQuery()
  const [retryGeo, { isLoading: isRetryingGeo }] = useRetryProxyGeoMutation()
  const providerOptions = useMemo(() => {
    const names = new Map<string, string>()
    for (const provider of providerConfig?.proxy.providers ?? []) {
      const name = provider.name.trim()
      if (name) names.set(name.toLocaleLowerCase('vi'), name)
    }
    for (const entry of data) {
      const name = entry.provider.trim()
      if (name && !names.has(name.toLocaleLowerCase('vi'))) names.set(name.toLocaleLowerCase('vi'), name)
    }
    return [
      { label: 'Tất cả nhà cung cấp', value: 'all' },
      ...[...names.values()]
        .sort((left, right) => left.localeCompare(right, 'vi'))
        .map((provider) => ({ label: provider, value: provider })),
      ...(data.some((entry) => !entry.provider.trim()) ? [{ label: 'Không lưu trong lịch sử cũ', value: '__legacy__' }] : []),
    ]
  }, [data, providerConfig])
  const filteredData = useMemo(
    () =>
      selectedProvider === 'all'
        ? data
        : data.filter((entry) =>
            selectedProvider === '__legacy__'
              ? !entry.provider.trim()
              : entry.provider.trim().localeCompare(selectedProvider, 'vi', { sensitivity: 'base' }) === 0,
          ),
    [data, selectedProvider],
  )
  const hasGeoFailures = filteredData.some((entry) => entry.geoLookupAttempted && !entry.isp && !entry.country)
  const rows = useMemo<ProxyRow[]>(
    () => filteredData.map((entry, index) => ({ ...entry, key: `${entry.createdAt}-${entry.ip}-${index}` })).reverse(),
    [filteredData],
  )
  const { currentPage, pageSize, pageData, showPagination, handlePageChange } = useClientPagination(rows)
  const providerCount = new Set(filteredData.map((entry) => entry.provider).filter(Boolean)).size
  const ispStats = useMemo(() => {
    const groups = new Map<string, { name: string; count: number; ranges: Map<string, number> }>()
    for (const entry of filteredData) {
      const name = entry.isp.trim() || 'Chưa xác định'
      const key = name.toLocaleLowerCase('vi')
      const group = groups.get(key) ?? { name, count: 0, ranges: new Map<string, number>() }
      group.count += 1
      const range = getIpRange(entry.ip)
      group.ranges.set(range, (group.ranges.get(range) ?? 0) + 1)
      groups.set(key, group)
    }
    return [...groups.values()]
      .map((group) => ({ ...group, ranges: [...group.ranges.entries()].sort((left, right) => right[1] - left[1]) }))
      .sort((left, right) => right.count - left.count || left.name.localeCompare(right.name, 'vi'))
  }, [filteredData])
  const ispCount = ispStats.filter((group) => group.name !== 'Chưa xác định').length
  const ipRangeCount = useMemo(() => new Set(filteredData.map((entry) => getIpRange(entry.ip)).filter((range) => range !== 'Chưa xác định')).size, [filteredData])
  const provinceStats = useMemo(() => {
    const groups = new Map<string, { name: string; count: number }>()
    for (const entry of filteredData) {
      const name = getProvinceName(entry)
      const key = name.toLocaleLowerCase('vi')
      const group = groups.get(key)
      if (group) group.count += 1
      else groups.set(key, { name, count: 1 })
    }
    return [...groups.values()].sort((left, right) => right.count - left.count || left.name.localeCompare(right.name, 'vi'))
  }, [filteredData])
  const provinceCount = provinceStats.filter((group) => group.name !== 'Chưa xác định').length
  const columns: ListCardColumn<ProxyRow>[] = [
    {
      title: 'STT',
      dataIndex: 'index',
      key: 'index',
      render: (_, __, index) => (currentPage - 1) * pageSize + index + 1,
      mobile: { visible: true },
    },
    {
      title: 'IP/host',
      dataIndex: 'ip',
      key: 'ip',
      render: (value: string) => <span className="break-all font-semibold">{value}</span>,
      mobile: { visible: true },
    },
    { title: 'Nhà cung cấp', dataIndex: 'provider', key: 'provider', render: (value: string) => value || 'Không lưu trong lịch sử cũ' },
    {
      title: 'Nhà mạng',
      dataIndex: 'isp',
      key: 'isp',
      render: (value: string, entry) => value || (entry.geoLookupAttempted ? 'Không tra cứu được' : 'Đang tra cứu…'),
    },
    {
      title: 'Vị trí',
      key: 'location',
      render: (_, entry) => {
        const hasRegionInLocation =
          entry.region &&
          entry.city.split(',').some((part) => part.trim().localeCompare(entry.region.trim(), 'vi', { sensitivity: 'base' }) === 0)
        return (
          [entry.city, hasRegionInLocation ? '' : entry.region, entry.country].filter(Boolean).join(', ') ||
          (entry.geoLookupAttempted ? 'Không tra cứu được' : 'Đang tra cứu…')
        )
      },
    },
    {
      title: 'Thời gian',
      dataIndex: 'createdAt',
      key: 'createdAt',
      render: (value: string) => formatDate(value, 'date-time') || '—',
      mobile: { visible: true },
    },
  ]

  return (
    <div className="proxy-statistics-page flex min-w-0 flex-col gap-5">
      <PageSectionHeader
        icon={<BarChartOutlined />}
        title="Thống kê proxy"
        description="Lịch sử IP/host máy chủ proxy theo ngày."
        actions={
          <>
            <Form initialValues={{ date: dayjs() }} className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => {
                  handlePageChange(1, pageSize)
                  setSelectedProvider('all')
                  providerForm.setFieldValue('provider', 'all')
                  setSelectedDate(formatDate(value, 'ymd-dash') || dayjs().format('YYYY-MM-DD'))
                }}
              />
            </Form>
            <Form
              form={providerForm}
              initialValues={{ provider: 'all' }}
              className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0"
            >
              <FloatingField
                name="provider"
                label="Nhà cung cấp"
                type="select"
                options={providerOptions}
                style={STYLES.DEFAULT}
                onChange={(value) => {
                  handlePageChange(1, pageSize)
                  setSelectedProvider(String(value ?? 'all'))
                }}
              />
            </Form>
            <ActionButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
              Làm mới
            </ActionButton>
            {hasGeoFailures && (
              <ActionButton variant="secondary" loading={isRetryingGeo} onClick={() => retryGeo(selectedDate)}>
                Tra cứu lại IP
              </ActionButton>
            )}
          </>
        }
      />
      {isLoading ? (
        <PageSkeleton />
      ) : (
        <>
          <section className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-5">
            <StatisticCard label="Tổng Proxy" value={filteredData.length} tone="blue" badge="Proxy" />
            <StatisticCard label="Nhà cung cấp" value={providerCount} tone="violet" badge="Provider" />
            <StatisticCard label="Nhà mạng" value={ispCount} tone="cyan" badge="ISP" />
            <StatisticCard label="Số dải IP" value={ipRangeCount} tone="amber" badge="Dải IP" />
            <StatisticCard label="Số tỉnh/thành" value={provinceCount} tone="emerald" badge="Province" />
          </section>
          {ispStats.length > 0 && (
            <section className="flex flex-col gap-4">
              <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">Số proxy theo ISP (nhà mạng)</h3>
              <div className="grid w-full grid-cols-1 gap-4 min-[420px]:grid-cols-[repeat(auto-fit,minmax(320px,1fr))]">
                {ispStats.map(({ name, count, ranges }) => (
                  <StatisticCard
                    key={name.toLocaleLowerCase('vi')}
                    label={name}
                    value={count}
                    badge="Proxy"
                    description={<div className="flex flex-wrap items-center gap-1.5">
                      <span className="mr-1 font-medium">Dải IP:</span>
                      {ranges.map(([range, total]) => (
                        <span key={range} title={`${range} : ${total} proxy`} className="inline-flex items-center rounded-md border border-violet-200 bg-violet-50 px-2 py-1 text-xs font-bold tabular-nums text-violet-700">
                          <span>{range}</span>
                          <span className="mx-1 text-violet-400">:</span>
                          <span className="text-emerald-700">{total}</span>
                        </span>
                      ))}
                    </div>}
                    tone={name === 'Chưa xác định' ? 'amber' : 'blue'}
                    className="min-w-0 break-words"
                  />
                ))}
              </div>
            </section>
          )}
          {provinceStats.length > 0 && (
            <section className="flex flex-col gap-4">
              <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">Số proxy theo tỉnh/thành</h3>
              <div className="grid w-full grid-cols-1 gap-4 min-[420px]:grid-cols-[repeat(auto-fill,minmax(180px,1fr))]">
                {provinceStats.map(({ name, count }) => (
                  <StatisticCard
                    key={name.toLocaleLowerCase('vi')}
                    label={name}
                    value={count}
                    badge="Proxy"
                    tone={name === 'Chưa xác định' ? 'amber' : 'emerald'}
                    className="min-w-0 break-words"
                  />
                ))}
              </div>
            </section>
          )}
          {isError ? (
            <div className="text-red-600">Không tải được lịch sử proxy.</div>
          ) : (
            <>
              <div className="md:hidden">
                <ListCardTable
                  columns={columns}
                  dataSource={pageData}
                  rowKey="key"
                  emptyText={`Không có proxy ngày ${formatDate(selectedDate, 'dmy')}`}
                />
                {showPagination && (
                  <TablePagination
                    current={currentPage}
                    pageSize={pageSize}
                    total={rows.length}
                    onChange={handlePageChange}
                    className="mt-3 rounded-2xl !border-t-0"
                  />
                )}
              </div>
              <div className="hidden md:block">
                <WrapTable>
                  <Table
                    className="app-table proxy-table"
                    columns={columns}
                    dataSource={pageData}
                    rowKey="key"
                    scroll={{ x: 760 }}
                    pagination={false}
                    locale={{ emptyText: <Empty description={`Không có proxy ngày ${formatDate(selectedDate, 'dmy')}`} /> }}
                  />
                  {showPagination && (
                    <TablePagination current={currentPage} pageSize={pageSize} total={rows.length} onChange={handlePageChange} />
                  )}
                </WrapTable>
              </div>
            </>
          )}
        </>
      )}
    </div>
  )
}
