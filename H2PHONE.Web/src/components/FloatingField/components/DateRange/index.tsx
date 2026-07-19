import { DatePicker } from 'antd'
import type { RangePickerProps } from 'antd/es/date-picker'
import React from 'react'

type DateRangeFormProps = RangePickerProps & {
  floated?: boolean
  placeholderRange?: [string, string]
  required?: boolean
  dateFormat?: string
  fieldClassName?: string
}
export default function DateRangeForm({
  value,
  floated,
  placeholderRange,
  required,
  fieldClassName,
  dateFormat,
  ...restProps
}: DateRangeFormProps) {
  const hasStart = Array.isArray(value) && value[0]
  const hasEnd = Array.isArray(value) && value[1]

  const [startPH, endPH] = placeholderRange || ['Từ ngày', 'Đến ngày']

  const showStartOverlay = !hasStart && !floated
  const showEndOverlay = !hasEnd && !floated
  return (
    <div className="relative w-full">
      {showStartOverlay && (
        <span className="pointer-events-none absolute left-[11px] top-1/2 -translate-y-1/2 text-[#bfbfbf] text-[14px] z-10 flex items-center">
          {startPH}
          {required && <span className="text-[#ff4d4f] ml-1">*</span>}
        </span>
      )}

      {showEndOverlay && (
        <span className="pointer-events-none absolute left-[calc(50%+11px)] top-1/2 -translate-y-1/2 text-[#bfbfbf] text-[14px] z-10 flex items-center">
          {endPH}
          {required && <span className="text-[#ff4d4f] ml-1">*</span>}
        </span>
      )}

      <DatePicker.RangePicker
        {...restProps}
        value={value ?? null}
        placeholder={[' ', ' '] as any}
        format={dateFormat}
        className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`}
        allowClear
      />
    </div>
  )
}
