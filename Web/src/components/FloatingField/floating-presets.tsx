import dayjs, { Dayjs } from 'dayjs'
import type { FloatingFieldConfig, FloatingFieldStyle } from './types'

export const STYLES = {
  DEFAULT: {
    className: 'w-full',
    fieldClassName: 'border-[#A3CCFF] focus:border-[#2350DB] font-medium',
    topBg: '#FFFFFF',
    gapPx: 3,
  } as FloatingFieldStyle,
}

export const CONFIGS = {
  SELECT_MULTI: {
    select: {
      mode: 'multiple',
      showSearch: true,
    },
  } as FloatingFieldConfig,

  SELECT_MULTI_ALL: {
    select: {
      mode: 'multiple',
      withAllOption: true,
      showSearch: true,
    },
  } as FloatingFieldConfig,

  SELECT_USER: {
    select: {
      showAvatar: true,
      showSearch: true,
    },
  } as FloatingFieldConfig,

  SELECT_USER_GROUP: {
    select: {
      showAvatar: true,
      showSearch: true,
      withAllOption: true,
      mode: 'multiple',
    },
  } as FloatingFieldConfig,
  SELECT_EMAIL_TAGS: {
    select: {
      mode: 'tags',
      maxTagCount: 'responsive',
    },
  } as FloatingFieldConfig,

  DATE_RANGE: {
    date: {
      placeholderRange: ['Ngày bắt đầu', 'Ngày kết thúc'],
      format: 'DD/MM/YYYY',
    },
  } as FloatingFieldConfig,

  DATE_FROM_TODAY: {
    date: {
      format: 'DD/MM/YYYY',
      disabledDate: (current?: Dayjs) => {
        if (!current) return false
        return current.isBefore(dayjs().startOf('day'))
      },
    },
  } as FloatingFieldConfig,
  DATE_NO_FUTURE: {
    date: {
      format: 'DD/MM/YYYY',
      disabledDate: (current?: Dayjs) => {
        if (!current) return false
        return current.isAfter(dayjs().endOf('day'))
      },
    },
  } as FloatingFieldConfig,
  DATE_CURRENT_AND_PREV_3_DAYS: {
    date: {
      format: 'DD/MM/YYYY',
      disabledDate: (current?: Dayjs) => {
        if (!current) return false

        const today = dayjs().endOf('day')
        const minDate = dayjs().subtract(3, 'day').startOf('day')

        return current.isBefore(minDate) || current.isAfter(today)
      },
    },
  } as FloatingFieldConfig,
}
