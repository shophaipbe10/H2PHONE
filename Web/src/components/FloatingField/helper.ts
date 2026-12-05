import dayjs, { Dayjs } from 'dayjs'
import type { DateRange } from './types'

export const parseBorders = (s?: string) => {
  const res = { base: undefined as string | undefined, focus: undefined as string | undefined }
  if (!s) return res
  const hex = /#([0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})/
  const baseMatch = s.match(new RegExp(`(?:^|\\s)border-\\[(${hex.source})\\]`))
  const focusMatch = s.match(new RegExp(`(?:^|\\s)focus:border-\\[(${hex.source})\\]`))
  res.base = baseMatch?.[1]
  res.focus = focusMatch?.[1]
  return res
}

export const normalizeDateValue = (val: any) => {
  if (!val) return null
  if (dayjs.isDayjs(val)) return val
  if (typeof val === 'string' || val instanceof Date) {
    const d = dayjs(val)
    return d.isValid() ? d : null
  }
  if (val?.$d instanceof Date) {
    const d = dayjs(val.$d)
    return d.isValid() ? d : null
  }
  return null
}

export const normalizeDateRangeValue = (val: any): DateRange => {
  if (!val) return null

  if (Array.isArray(val) && val.length === 2) {
    const s = normalizeDateValue(val[0])
    const e = normalizeDateValue(val[1])
    if (!s && !e) return null
    return [s, e]
  }

  return null
}

export const normalizeTimeRangeValue = (value: any) => {
  if (!value || typeof value !== 'string') return null

  const [start, end] = value.split('-')

  if (!start || !end) return null

  return [dayjs(start, 'HH:mm'), dayjs(end, 'HH:mm')] as any
}
export const toNumber = (v: any) => {
  if (v === '' || v === null || v === undefined) return undefined
  if (typeof v === 'number') return Number.isFinite(v) ? v : undefined
  const s = String(v).replace(/[^\d-]/g, '') // bỏ . , space, v.v.
  if (s === '' || s === '-') return undefined
  const n = Number(s)
  return Number.isFinite(n) ? n : undefined
}

export const fmtVN = (n?: number) => (n == null ? '' : new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 }).format(n))

export const toNumberPercent = (v: any) => {
  if (v === '' || v === null || v === undefined) return undefined
  if (typeof v === 'number') return Number.isFinite(v) ? v : undefined
  let s = String(v).trim()
  s = s.replace(/[^\d.,-]/g, '')
  if (s === '' || s === '-' || s === ',' || s === '.') return undefined
  const lastComma = s.lastIndexOf(',')
  const lastDot = s.lastIndexOf('.')

  if (lastComma > lastDot) {
    s = s.replace(/\./g, '')
    s = s.replace(',', '.')
  } else {
    s = s.replace(/,/g, '')
  }

  const n = Number(s)
  return Number.isFinite(n) ? n : undefined
}

export const hasMeaningfulValue = (value: any) => value !== undefined && value !== null && String(value).trim() !== ''

export const formatTagsSingleToArray = (value: any): string[] => {
  if (value === undefined || value === null || value === '') return []
  if (Array.isArray(value)) return value
  return [String(value)]
}

export const formatTagsSingleToString = (value: any): string | undefined => {
  if (!value || (Array.isArray(value) && value.length === 0)) return undefined

  if (Array.isArray(value)) {
    const lastItem = value[value.length - 1]
    return lastItem !== undefined ? String(lastItem) : undefined
  }

  return String(value)
}
export const makeSafeClassName = (value: any) =>
  String(value || 'floating-field')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .replace(/[^a-zA-Z0-9_-]/g, '-')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '')
    .toLowerCase()
