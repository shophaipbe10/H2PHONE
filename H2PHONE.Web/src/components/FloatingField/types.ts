import type { Rule } from 'antd/es/form'
import { Dayjs } from 'dayjs'
import React from 'react'

export type FloatingType =
  | 'text'
  | 'number'
  | 'select'
  | 'password'
  | 'time'
  | 'date'
  | 'textarea'
  | 'numberPercent'
  | 'date-range'
  | 'time-range'

export type FloatingOption = {
  label: React.ReactNode
  value: string | number | boolean
  group?: string
  fullName?: string
  avatar?: any
  user?: any
}

export type NamePath = string | number | (string | number)[]

export interface FloatingFieldConfig {
  number?: {
    min?: number
    max?: number
  }
  select?: {
    mode?: 'single' | 'multiple' | 'tags' | 'tags-single'
    showAvatar?: boolean
    withAllOption?: boolean
    maxTagCount?: number | 'responsive'
    showSearch?: boolean
  }
  time?: {
    placeholderRange?: [string, string]
    needConfirm?: boolean
  }
  date?: {
    format?: string
    placeholderRange?: [string, string]
    disabledDate?: (current: Dayjs) => boolean
    showTime?: boolean
    timeFormat?: string
    needConfirm?: boolean
  }
  prefix?: React.ReactNode
  suffix?: React.ReactNode
  loading?: boolean
  allowClear?: boolean
}
export interface FloatingFieldStyle {
  className?: string
  fieldClassName?: string
  wrapperClassName?: string
  gapPx?: number
  topBg?: string
}
export type FloatingFieldProps = {
  name?: NamePath
  watchName?: NamePath
  label: string
  hideLabel?: boolean
  type?: FloatingType
  rules?: Rule[]
  required?: boolean
  disabled?: any
  options?: FloatingOption[]
  validateTrigger?: boolean

  style?: FloatingFieldStyle

  config?: FloatingFieldConfig
  disabledDate?: any
  value?: any
  onChange?: (value: any) => void
  tabFillValue?: string
  clearOnChange?: string | string[] | any[]
  clearOnChangeIf?: (value: any) => boolean
}

export type Field = {
  label: string
  name?: any
  type: FloatingType
  required?: boolean
  disabled?: boolean
  rules?: Rule[]
  options?: FloatingOption[]
}

export type DateRange = [Dayjs | null, Dayjs | null] | null
