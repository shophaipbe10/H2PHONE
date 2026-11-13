import { useEffect, useMemo, useState } from 'react'
import dayjs from 'dayjs'
import {
  BarChartOutlined,
  CloseOutlined,
  CopyOutlined,
  DownOutlined,
  EditOutlined,
  PlusOutlined,
  ReloadOutlined,
  SaveOutlined,
} from '@ant-design/icons'
import { Button, Checkbox, Empty, Form, message, Modal, Tooltip } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import type { ListCardColumn } from '@/components/ListCardTable'
import PageSectionHeader from '@/components/PageSectionHeader'
import StatisticCard, { type StatisticCardTone } from '@/components/StatisticCard'
import { useGetLinkQuotaStatisticsQuery, useUpdateLinkQuotaTargetMutation } from '@/services/linkQuota.service'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'
import type { LinkQuotaSavedData } from '@/types/linkQuota.type'
import { formatDate } from '@/utils/formatDate'
import { useDeferredRenderValue } from '@/hooks/useDeferredRenderValue'
import PageSkeleton from '@/components/PageSkeleton'
import { getProgressStatus, ProgressBar, ProgressPercentBadge } from '@/components/ProgressIndicator'
import { notiError } from '@/utils/notiError'
import LinkQuotaSavedDataTable from './_components/LinkQuotaSavedDataTable'
import './statistics.css'

const getToday = () => dayjs().format('YYYY-MM-DD')
const isGmailAccount = (account: string) => /@gmail\.com$/i.test(account.trim())
const isPhoneAccount = (account: string) => {
  const value = account.trim()
  return /^\+?[\d\s().-]+$/.test(value) && value.replace(/\D/g, '').length >= 8
}

export default function LinkQuotaStatisticsPage() {
  const [dateForm] = Form.useForm()
  const [targetForm] = Form.useForm<{ target: number; adjustment: number }>()
  const [targetAdjustment, setTargetAdjustment] = useState(0)
  const [targetAdjustmentMode, setTargetAdjustmentMode] = useState<'increase' | 'decrease'>('increase')
  const [selectedDate, setSelectedDate] = useState(getToday)
  const [selectedMode, setSelectedMode] = useState<'all' | 'auto' | 'manual'>('all')
  const [selectedRunType, setSelectedRunType] = useState<'reg' | 'no_reg' | 'login'>('reg')
  const [expandedLinkUrl, setExpandedLinkUrl] = useState<string | null>(null)
  const [editingTarget, setEditingTarget] = useState<{ url: string; target: number } | null>(null)
  const [updateTarget, { isLoading: isUpdatingTarget }] = useUpdateLinkQuotaTargetMutation()
  const { data, isLoading, isFetching, refetch } = useGetLinkQuotaStatisticsQuery({
    date: selectedDate,
    mode: selectedRunType === 'reg' ? selectedMode : 'auto',
    runType: selectedRunType,
  }, { pollingInterval: selectedRunType === 'login' ? 5000 : 0 })
  const { data: providerConfig, isLoading: isLoadingProviderConfig } = useGetProviderConfigQuery()
  const deferredData = useDeferredRenderValue(data)
  const resolvedData = useMemo(() => {
    if (!deferredData || !providerConfig) return undefined
    const preferredSetName = selectedRunType === 'no_reg' ? 'NO_REG' : selectedRunType === 'login' ? 'AUTO LOGIN' : 'REG'
    const codesByValue = new Map<string, Array<{ enabled: boolean; tag?: string; setName: string }>>()
    for (const codeSet of providerConfig.codeConfigs) {
      for (const code of codeSet.codes) {
        const key = code.value.trim().toLowerCase()
        codesByValue.set(key, [...(codesByValue.get(key) ?? []), { ...code, setName: codeSet.name }])
      }
    }
    const relevantCodes = (url: string) => {
      const codes = codesByValue.get(url.trim().toLowerCase()) ?? []
      const preferred = codes.filter((code) => code.setName.toUpperCase() === preferredSetName)
      return preferred.length ? preferred : codes
    }
    const links = deferredData.links
      .filter((link) => {
        const codes = relevantCodes(link.url)
        return !codes.length || codes.some((code) => code.enabled)
      })
      .map((link) => ({
        ...link,
        tag: relevantCodes(link.url).find((code) => code.enabled && code.tag?.trim())?.tag ?? link.tag,
      }))
    return {
      ...deferredData,
      links,
      totalLinks: links.length,
      totalTarget: links.reduce((total, link) => total + link.target, 0),
      totalCompleted: links.reduce((total, link) => total + link.completed, 0),
      totalReserved: links.reduce((total, link) => total + link.reserved, 0),
      totalRemaining: links.reduce((total, link) => total + link.remaining, 0),
    }
  }, [deferredData, providerConfig, selectedRunType])
  const isPreparingData = isLoading || isLoadingProviderConfig || (Boolean(data) && !resolvedData)
  const accountTotals = useMemo(() => {
    const totals = { gmail: 0, phone: 0 }
    for (const link of resolvedData?.links ?? []) {
      for (const { account } of link.savedData) {
        if (isGmailAccount(account)) totals.gmail += 1
        if (isPhoneAccount(account)) totals.phone += 1
      }
    }
    return totals
  }, [resolvedData])

  const toggleLink = (url: string) => {
    setExpandedLinkUrl((currentUrl) => (currentUrl === url ? null : url))
  }

  const handleLinkHeaderKeyDown = (event: React.KeyboardEvent<HTMLDivElement>, url: string) => {
    if (event.key !== 'Enter' && event.key !== ' ') return
    event.preventDefault()
    toggleLink(url)
  }

  const openTargetEditor = (url: string, target: number) => {
    setEditingTarget({ url, target })
    setTargetAdjustment(0)
    setTargetAdjustmentMode('increase')
    targetForm.setFieldsValue({ target, adjustment: 0 })
  }

  const closeTargetEditor = () => {
    if (isUpdatingTarget) return
    setEditingTarget(null)
    setTargetAdjustment(0)
    setTargetAdjustmentMode('increase')
    targetForm.resetFields()
  }

  const saveTarget = async () => {
    try {
      if (!editingTarget) return
      const { adjustment } = await targetForm.validateFields()
      const totalTarget = editingTarget.target + (targetAdjustmentMode === 'increase' ? adjustment : -adjustment)
      await updateTarget({
        date: selectedDate,
        runType: selectedRunType,
        url: editingTarget.url,
        target: totalTarget,
      }).unwrap()
      message.success(`Đã đổi mục tiêu thành ${totalTarget}`)
      setEditingTarget(null)
      setTargetAdjustment(0)
      setTargetAdjustmentMode('increase')
      targetForm.resetFields()
    } catch (error) {
      if (typeof error === 'object' && error && 'errorFields' in error) return
      notiError(error, 'Không thể cập nhật mục tiêu LinkQuota')
    }
  }

  const targetEditButton = (url: string, target: number) => (
    <Tooltip title="Chỉnh sửa mục tiêu">
      <Button
        type="primary"
        shape="circle"
        size="small"
        icon={<PlusOutlined />}
        aria-label={`Chỉnh sửa mục tiêu ${url}`}
        onClick={(event) => {
          event.stopPropagation()
          openTargetEditor(url, target)
        }}
      />
    </Tooltip>
  )

  const copyLinkData = async (event: React.MouseEvent<HTMLElement>, savedData: LinkQuotaSavedData[]) => {
    event.stopPropagation()
    const ids = savedData.map((item) => item.data.trim()).filter((id) => id && id.toUpperCase() !== 'ID NULL')

    if (!ids.length) {
      message.warning('Không có ID để copy')
      return
    }

    try {
      await navigator.clipboard.writeText(ids.join('\n'))
      message.success(`Đã copy ${ids.length} ID`)
    } catch (error) {
      notiError(error, 'Không thể copy ID')
    }
  }

  const copyLinkDataButton = (savedData: LinkQuotaSavedData[]) => (
    <Tooltip title="Copy toàn bộ ID">
      <Button
        shape="circle"
        size="small"
        icon={<CopyOutlined />}
        aria-label="Copy toàn bộ ID trong cột Dữ liệu"
        onClick={(event) => copyLinkData(event, savedData)}
      />
    </Tooltip>
  )

  useEffect(() => {
    let currentDate = getToday()
    const timer = window.setInterval(() => {
      const nextDate = getToday()
      if (nextDate === currentDate) return

      setSelectedDate((value) => {
        if (value !== currentDate) return value
        dateForm.setFieldValue('date', dayjs(nextDate))
        setExpandedLinkUrl(null)
        return nextDate
      })
      currentDate = nextDate
    }, 30_000)

    return () => window.clearInterval(timer)
  }, [dateForm])

  const summaryItems: Array<{ label: string; value: number; tone: StatisticCardTone }> = [
    { label: 'Tổng link', value: resolvedData?.totalLinks ?? 0, tone: 'blue' },
    { label: 'Mục tiêu', value: resolvedData?.totalTarget ?? 0, tone: 'violet' },
    { label: 'Đã hoàn thành', value: resolvedData?.totalCompleted ?? 0, tone: 'emerald' },
    { label: 'Đang giữ chỗ', value: resolvedData?.totalReserved ?? 0, tone: 'amber' },
    { label: 'Còn lại', value: resolvedData?.totalRemaining ?? 0, tone: 'cyan' },
    { label: 'Tổng Gmail', value: accountTotals.gmail, tone: 'violet' },
    { label: 'Tổng SĐT', value: accountTotals.phone, tone: 'blue' },
  ]

  const columns = useMemo<ListCardColumn<LinkQuotaSavedData>[]>(
    () => [
      {
        title: '#',
        key: 'index',
        width: 64,
        mobile: { visible: true },
        render: (_: unknown, _record, index) => <span className="tabular-nums text-[var(--text-tertiary)]">{index + 1}</span>,
      },
      {
        title: 'Chế độ',
        dataIndex: 'saveMode',
        key: 'saveMode',
        width: 112,
        mobile: { visible: true },
        render: (saveMode: LinkQuotaSavedData['saveMode']) => (
          <Badge tone={saveMode === 'manual' ? 'warning' : 'processing'} className="px-2 py-1">
            {saveMode === 'manual' ? 'Tay' : 'Auto'}
          </Badge>
        ),
      },
      {
        title: 'Dữ liệu',
        dataIndex: 'data',
        key: 'data',
        mobile: { visible: true, className: 'min-[420px]:col-span-2' },
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value}</div>,
      },
      {
        title: 'Tài khoản',
        dataIndex: 'account',
        key: 'account',
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Mật khẩu',
        dataIndex: 'password',
        key: 'password',
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Hoạt động',
        dataIndex: 'activityCount',
        key: 'activityCount',
        width: 120,
        align: 'center',
        mobile: { visible: true },
        render: (value: number) => <span className="tabular-nums font-semibold text-[var(--text-primary)]">{value ?? 0}</span>,
      },
      {
        title: 'Ngày hoạt động',
        dataIndex: 'activityDates',
        key: 'activityDates',
        width: 170,
        align: 'center',
        mobile: { visible: true },
        render: (dates: Record<string, number> | undefined) => {
          const entries = Object.entries(dates ?? {}).sort(([first], [second]) => second.localeCompare(first))
          return entries.length ? (
            <div className="flex flex-col items-center gap-1 tabular-nums text-[var(--text-primary)]">
              {entries.map(([date, count]) => <span key={date}>{dayjs(date).format('DD/MM/YYYY')}: {count}</span>)}
            </div>
          ) : <span className="text-[var(--text-tertiary)]">--</span>
        },
      },
      {
        title: 'Thiết bị',
        dataIndex: 'deviceId',
        key: 'deviceId',
        width: 224,
        align: 'center',
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Thời gian',
        dataIndex: 'createdAt',
        key: 'createdAt',
        width: 208,
        align: 'center',
        render: (value: string) => (
          <div className="whitespace-nowrap font-semibold text-[var(--text-primary)]">{formatDate(value, 'date-time') || '--'}</div>
        ),
      },
    ],
    [],
  )

  const loginColumns = useMemo<ListCardColumn<LinkQuotaSavedData>[]>(() => [
    { title: '#', key: 'index', width: 64, mobile: { visible: true },
      render: (_: unknown, _record, index) => index + 1 },
    { title: 'Tài khoản', dataIndex: 'account', key: 'account', mobile: { visible: true },
      render: (value: string) => <span className="break-all font-semibold">{value}</span> },
    { title: 'Mật khẩu', dataIndex: 'password', key: 'password', mobile: { visible: true },
      render: (value: string) => <span className="break-all">{value}</span> },
    { title: 'Thời gian chạy', dataIndex: 'loginRunAt', key: 'loginRunAt', width: 190,
      mobile: { visible: true },
      render: (value: string | null | undefined) =>
        <span className="whitespace-nowrap">{value ? formatDate(value, 'date-time') : '--'}</span> },
    { title: 'Trạng thái', dataIndex: 'loginStatus', key: 'loginStatus', width: 160,
      align: 'right', mobile: { visible: true },
      render: (value: LinkQuotaSavedData['loginStatus']) =>
        <Badge tone={value === 'completed' ? 'success' : value === 'running' ? 'warning' : 'default'}>
          {value === 'completed' ? 'Đã chạy' : value === 'running' ? 'Đang chạy' : 'Chưa chạy'}
        </Badge> },
  ], [])

  return (
    <div className="link-quota-statistics-page flex flex-col gap-5">
      <PageSectionHeader
        icon={<BarChartOutlined />}
        title="Thống kê LinkQuota"
        description="Hiển thị toàn bộ dữ liệu trong file LinkQuota theo ngày."
        actions={
          <>
            <Form
              form={dateForm}
              initialValues={{ date: dayjs() }}
              className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0"
            >
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => {
                  setExpandedLinkUrl(null)
                  setSelectedDate(formatDate(value, 'ymd-dash') || getToday())
                }}
              />
            </Form>
            <Form initialValues={{ runType: 'reg' }} className="w-full sm:min-w-[180px] lg:w-[200px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="runType"
                label="Loại lượt"
                type="select"
                style={STYLES.DEFAULT}
                options={[
                  { label: 'REG', value: 'reg' },
                  { label: 'NO REG', value: 'no_reg' },
                  { label: 'AUTO LOGIN', value: 'login' },
                ]}
                onChange={(value) => {
                  setExpandedLinkUrl(null)
                  setSelectedRunType(value === 'no_reg' ? 'no_reg' : value === 'login' ? 'login' : 'reg')
                }}
              />
            </Form>
            {selectedRunType === 'reg' && (
              <Form initialValues={{ mode: 'all' }} className="w-full sm:min-w-[180px] lg:w-[200px] [&_.ant-form-item]:!mb-0">
                <FloatingField
                  name="mode"
                  label="Chế độ lưu"
                  type="select"
                  style={STYLES.DEFAULT}
                  options={[
                    { label: 'Tất cả', value: 'all' },
                    { label: 'Auto', value: 'auto' },
                    { label: 'Bằng tay', value: 'manual' },
                  ]}
                  onChange={(value) => {
                    setExpandedLinkUrl(null)
                    setSelectedMode((value as 'all' | 'auto' | 'manual') || 'all')
                  }}
                />
              </Form>
            )}
            <ActionButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
              Làm mới
            </ActionButton>
          </>
        }
      />

      {!isPreparingData && (
        <section className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 md:grid-cols-3 2xl:grid-cols-10">
          {summaryItems.map((item, index) => (
            <StatisticCard
              key={item.label}
              label={item.label}
              value={item.value}
              tone={item.tone}
              badge="Quota"
              className={index < 5 ? '2xl:col-span-2' : '2xl:col-span-5'}
            />
          ))}
        </section>
      )}

      {isPreparingData ? (
        <PageSkeleton />
      ) : !resolvedData?.links.length ? (
        <div className="flex min-h-[360px] items-center justify-center rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <Empty description={`Không có dữ liệu LinkQuota ngày ${formatDate(selectedDate, 'dmy')}`} />
        </div>
      ) : selectedRunType === 'no_reg' ? (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
          {resolvedData.links.map((link, linkIndex) => (
            <section
              key={link.url}
              className="min-w-0 overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]"
            >
              <div className="p-4">
                <div className="flex min-w-0 items-start justify-between gap-3">
                  <div className="min-w-0">
                    <div className="text-xs font-semibold uppercase tracking-wide text-blue-600">Link {linkIndex + 1}</div>
                    <div className="mt-1 flex flex-wrap items-center gap-2">
                      <span className="break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{link.url}</span>
                      {link.tag && <Badge tone="purple">{link.tag}</Badge>}
                      <Badge tone="blue">Hoạt động: 0</Badge>
                    </div>
                  </div>
                  <div className="flex shrink-0 items-center gap-2">
                    {targetEditButton(link.url, link.target)}
                    <ProgressPercentBadge completed={link.completed} target={link.target} />
                  </div>
                </div>

                <ProgressBar completed={link.completed} target={link.target} className="mt-3" />
              </div>

              <div className="border-t border-[#AAD6FF] p-4">
                <div className="grid grid-cols-2 gap-3 min-[420px]:grid-cols-4 md:grid-cols-2 xl:grid-cols-4">
                  {[
                    { label: 'Mục tiêu', value: link.target, className: 'border-violet-200 bg-violet-50 text-violet-950' },
                    { label: 'Hoàn thành', value: link.completed, className: 'border-emerald-200 bg-emerald-50 text-emerald-950' },
                    { label: 'Giữ chỗ', value: link.reserved, className: 'border-amber-200 bg-amber-50 text-amber-950' },
                    { label: 'Còn lại', value: link.remaining, className: 'border-blue-200 bg-blue-50 text-blue-950' },
                  ].map((item) => (
                    <div key={item.label} className={`rounded-xl border p-3 text-center ${item.className}`}>
                      <div className="text-xs text-[var(--text-tertiary)]">{item.label}</div>
                      <div className="mt-1 text-lg font-bold tabular-nums">{item.value}</div>
                    </div>
                  ))}
                </div>
              </div>
            </section>
          ))}
        </div>
      ) : (
        <div className="flex flex-col gap-5">
          {resolvedData.links.map((link, linkIndex) => {
            const progress = getProgressStatus(link.completed, link.target)
            const isExpanded = expandedLinkUrl === link.url
            const gmailCount = link.savedData.filter(({ account }) => isGmailAccount(account)).length
            const phoneCount = link.savedData.filter(({ account }) => isPhoneAccount(account)).length
            const activeCount = link.savedData.filter(({ activityCount }) => activityCount > 0).length

            return (
              <section
                key={link.url}
                className="link-quota-stat-card overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]"
              >
                <div
                  role="button"
                  tabIndex={0}
                  aria-expanded={isExpanded}
                  onClick={() => toggleLink(link.url)}
                  onKeyDown={(event) => handleLinkHeaderKeyDown(event, link.url)}
                  className={`cursor-pointer p-4 outline-none transition hover:brightness-[0.98] focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-blue-500 ${isExpanded ? 'border-b border-[#AAD6FF]' : ''} ${progress.surfaceClassName}`}
                >
                  <div className="link-quota-stat-summary flex flex-col gap-3">
                    <div className="link-quota-stat-title min-w-0">
                      <div className="text-xs font-semibold uppercase tracking-wide text-blue-600">Link {linkIndex + 1}</div>
                      <div className="mt-1 flex flex-wrap items-center gap-2">
                        <span className="break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{link.url}</span>
                        {link.tag && <Badge tone="purple">{link.tag}</Badge>}
                      </div>
                    </div>
                    <div className="link-quota-stat-metrics flex min-w-0 flex-wrap items-center gap-2">
                      <div className="flex items-center gap-1.5">
                        <Badge tone="default">Mục tiêu: {link.target}</Badge>
                        {(selectedRunType === 'login' || selectedMode !== 'manual') && targetEditButton(link.url, link.target)}
                        {selectedRunType === 'reg' && copyLinkDataButton(link.savedData)}
                      </div>
                      <Badge tone="success">Hoàn thành: {link.completed}</Badge>
                      <Badge tone="blue">SĐT: {phoneCount}</Badge>
                      <Badge tone="purple">Gmail: {gmailCount}</Badge>
                      {selectedRunType === 'reg' && <Badge tone="blue">Hoạt động: {activeCount}</Badge>}
                      <Badge tone="warning">Giữ chỗ: {link.reserved}</Badge>
                      <Badge tone="processing">Còn: {link.remaining}</Badge>
                      <ProgressPercentBadge completed={link.completed} target={link.target} />
                      <DownOutlined
                        className={`self-center text-sm text-blue-600 transition-transform duration-200 ${isExpanded ? 'rotate-180' : ''}`}
                      />
                    </div>
                  </div>

                  <ProgressBar completed={link.completed} target={link.target} className="mt-3" />
                </div>

                {isExpanded &&
                  (link.savedData.length === 0 ? (
                    <div className="p-8">
                      <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Liên kết chưa có dữ liệu đã lưu" />
                    </div>
                  ) : (
                    <LinkQuotaSavedDataTable
                      key={`${selectedDate}:${selectedMode}:${selectedRunType}:${link.url}`}
                      columns={selectedRunType === 'login' ? loginColumns : columns}
                      dataSource={link.savedData}
                    />
                  ))}
              </section>
            )
          })}
        </div>
      )}

      <Modal
        rootClassName="link-quota-target-modal"
        open={Boolean(editingTarget)}
        onCancel={closeTargetEditor}
        width={560}
        centered
        destroyOnClose
        closable={false}
        title={
          <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
            <div className="flex items-center justify-between gap-4">
              <div className="flex min-w-0 items-center gap-3">
                <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
                  <EditOutlined />
                </div>
                <div className="min-w-0">
                  <h3 className="m-0 truncate text-lg font-bold text-[var(--text-primary)]">Chỉnh sửa mục tiêu LinkQuota</h3>
                  <div className="mt-1 text-sm font-normal text-slate-500">Cập nhật mục tiêu riêng cho link trong ngày đã chọn.</div>
                </div>
              </div>
              <button
                type="button"
                onClick={closeTargetEditor}
                disabled={isUpdatingTarget}
                aria-label="Đóng modal"
                className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA] disabled:cursor-not-allowed disabled:opacity-60"
              >
                <CloseOutlined className="text-sm" />
              </button>
            </div>
          </div>
        }
        footer={
          <div className="flex justify-end gap-2 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF]">
            <ActionButton
              variant="neutral"
              onClick={closeTargetEditor}
              disabled={isUpdatingTarget}
              className="border border-[#AAD6FF] hover:border-[#2350DB]"
            >
              Huỷ
            </ActionButton>
            <ActionButton variant="primary" icon={<SaveOutlined />} loading={isUpdatingTarget} onClick={saveTarget}>
              Lưu mục tiêu
            </ActionButton>
          </div>
        }
        styles={{
          header: { padding: 0, marginBottom: 0, borderBottom: 'none', background: 'transparent' },
          content: { padding: 0, overflow: 'hidden', borderRadius: 20, background: '#fff' },
          body: { padding: 0 },
          footer: { padding: 0, marginTop: 0, borderTop: 'none' },
        }}
      >
        <div className="bg-slate-50 px-5 py-5">
          <Form form={targetForm} layout="vertical" className="link-quota-target-form [&_.ant-form-item]:!mb-0">
            <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div className="rounded-xl border border-[#AAD6FF] bg-blue-50/50 px-4 py-3">
                <div className="text-xs text-[var(--text-tertiary)]">Link đang chỉnh sửa</div>
                <div className="mt-1 break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{editingTarget?.url}</div>
              </div>
              <FloatingField
                name="target"
                label="Mục tiêu gốc"
                type="number"
                disabled
                required
                rules={[
                  { type: 'number', min: 0, message: 'Mục tiêu phải từ 0 trở lên' },
                  {
                    validator: (_, value) =>
                      Number.isInteger(value) ? Promise.resolve() : Promise.reject(new Error('Mục tiêu phải là số nguyên')),
                  },
                ]}
                style={STYLES.DEFAULT}
                config={{ number: { min: 0 } }}
              />
              <Checkbox
                checked={targetAdjustmentMode === 'decrease'}
                onChange={(event) => setTargetAdjustmentMode(event.target.checked ? 'decrease' : 'increase')}
              >
                Giảm mục tiêu
              </Checkbox>
              <FloatingField
                name="adjustment"
                label="Số lượng cần điều chỉnh"
                type="number"
                onChange={(value) => setTargetAdjustment(typeof value === 'number' && Number.isFinite(value) ? value : 0)}
                required
                rules={[
                  { type: 'number', min: 0, message: 'Số lượng điều chỉnh phải từ 0 trở lên' },
                  {
                    validator: (_, value) =>
                      Number.isInteger(value) ? Promise.resolve() : Promise.reject(new Error('Số lượng điều chỉnh phải là số nguyên')),
                  },
                  {
                    validator: (_, value) =>
                      typeof value !== 'number' || !editingTarget || targetAdjustmentMode === 'increase' || value <= editingTarget.target
                        ? Promise.resolve()
                        : Promise.reject(new Error('Tổng mục tiêu mới phải từ 0 trở lên')),
                  },
                ]}
                style={STYLES.DEFAULT}
                config={{ number: { min: 0 } }}
              />
              <div className="flex flex-wrap gap-2 text-xs text-[var(--text-tertiary)]">
                <Badge tone="default">
                  Tổng mục tiêu mới:{' '}
                  {(editingTarget?.target ?? 0) + (targetAdjustmentMode === 'increase' ? targetAdjustment : -targetAdjustment)}
                </Badge>
                <Badge tone="processing">Ngày: {formatDate(selectedDate, 'dmy')}</Badge>
                <Badge tone="blue">{selectedRunType === 'no_reg' ? 'NO REG' : selectedRunType === 'login' ? 'AUTO LOGIN' : 'REG'}</Badge>
              </div>
            </section>
          </Form>
        </div>
      </Modal>
    </div>
  )
}
