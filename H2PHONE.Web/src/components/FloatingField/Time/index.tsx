import { TimePicker } from 'antd'
import dayjs from 'dayjs'
import { useEffect, useState } from 'react'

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
  const [innerValue, setInnerValue] = useState<any>(toDayjsTime(value))

  useEffect(() => {
    setInnerValue(toDayjsTime(value))
  }, [value])

  const handleChange = (time: any) => {
    setInnerValue(time)

    if (!time) {
      onChange?.(undefined)
      return
    }

    if (!needConfirm) {
      onChange?.(formatSingleTime(time))
    }
  }

  const handleOk = (time: any) => {
    setInnerValue(time)
    onChange?.(formatSingleTime(time))
  }

  return (
    <TimePicker
      rootClassName={wrapCls}
      value={innerValue}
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
    />
  )
}
