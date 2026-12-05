import { TimePicker } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'

type TimeFormProps = {
  value?: any
  onChange?: (value: any) => void
  disabled?: boolean
  fieldClassName?: string
  allowClear?: boolean
  needConfirm?: boolean
  wrapCls?: string
  onFocus?: () => void
  onBlur?: () => void
}

const toDayjsTime = (value: any) => {
  if (!value) return null
  if (dayjs.isDayjs(value)) return value

  const parsed = dayjs(String(value), 'HH:mm')
  return parsed.isValid() ? parsed : null
}

const formatSingleTime = (value: any) => {
  if (!value) return undefined
  return dayjs(value).format('HH:mm')
}

export default function TimeForm({
  value,
  onChange,
  disabled,
  fieldClassName,
  allowClear = true,
  needConfirm,
  wrapCls,
  onFocus,
  onBlur
}: TimeFormProps) {
  const [pendingValue, setPendingValue] = useState<any>(null)
  const [isPickerOpen, setIsPickerOpen] = useState(false)
  const pickerValue = needConfirm && isPickerOpen ? pendingValue : toDayjsTime(value)

  const handleChange = (time: any) => {
    if (!time) {
      setPendingValue(null)
      onChange?.(undefined)
      return
    }

    if (needConfirm) setPendingValue(time)
    else onChange?.(formatSingleTime(time))
  }

  const handleOk = (time: any) => {
    setPendingValue(time)
    onChange?.(formatSingleTime(time))
  }

  const handleOpenChange = (open: boolean) => {
    setIsPickerOpen(open)
    if (open) setPendingValue(toDayjsTime(value))
  }

  return (
    <TimePicker
      rootClassName={wrapCls}
      value={pickerValue}
      format='HH:mm'
      minuteStep={5}
      placeholder=' '
      popupClassName='ff-time-popup'
      className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`}
      disabled={disabled}
      allowClear={allowClear}
      needConfirm={needConfirm}
      onFocus={onFocus}
      onBlur={onBlur}
      onChange={handleChange}
      onOk={handleOk}
      onOpenChange={handleOpenChange}
    />
  )
}
