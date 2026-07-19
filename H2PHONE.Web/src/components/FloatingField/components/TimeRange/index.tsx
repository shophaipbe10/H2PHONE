import { TimePicker } from 'antd'
import type { RangePickerProps } from 'antd/es/date-picker'
import dayjs from 'dayjs'
import React, { useMemo } from 'react'

type TimeRangeFormProps = Omit<RangePickerProps, 'value' | 'onChange'> & {
  value?: [any, any] | null
  onChange?: (value?: string) => void
  floated?: boolean
  placeholderRange?: [string, string]
  required?: boolean
  fieldClassName?: string
}

export default function TimeRangeForm({
  value,
  onChange,
  floated,
  placeholderRange,
  required,
  fieldClassName,
  ...restProps
}: TimeRangeFormProps) {
  const startDayjs = Array.isArray(value) ? value[0] : null
  const endDayjs = Array.isArray(value) ? value[1] : null

  const startStr = startDayjs?.format('HH:mm')
  const endStr = endDayjs?.format('HH:mm')

  const pickerValue = useMemo(() => {
    return startStr && endStr ? ([dayjs(startStr, 'HH:mm'), dayjs(endStr, 'HH:mm')] as any) : null
  }, [startStr, endStr])

  const [startPH, endPH] = placeholderRange || ['Từ giờ', 'Đến giờ']

  const showStartOverlay = !startDayjs && !floated
  const showEndOverlay = !endDayjs && !floated

  return (
    <div className="relative w-full">
      {showStartOverlay && (
        <span className="pointer-events-none absolute left-[11px] top-1/2 z-10 flex -translate-y-1/2 items-center text-[14px] text-[#bfbfbf]">
          {startPH}
          {required && <span className="ml-1 text-[#ff4d4f]">*</span>}
        </span>
      )}

      {showEndOverlay && (
        <span className="pointer-events-none absolute left-[calc(50%+11px)] top-1/2 z-10 flex -translate-y-1/2 items-center text-[14px] text-[#bfbfbf]">
          {endPH}
          {required && <span className="ml-1 text-[#ff4d4f]">*</span>}
        </span>
      )}

      <TimePicker.RangePicker
        {...restProps}
        value={pickerValue}
        format="HH:mm"
        minuteStep={5}
        placeholder={[' ', ' '] as any}
        popupClassName="ff-time-range-popup"
        className={`h-10 w-full rounded-lg ${fieldClassName ?? ''}`}
        onChange={(times) => {
          if (!times?.[0] || !times?.[1]) {
            onChange?.(undefined)
            return
          }
          onChange?.(`${times[0].format('HH:mm')}-${times[1].format('HH:mm')}`)
        }}
      />
    </div>
  )
}
