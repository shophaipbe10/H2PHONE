import { Input } from 'antd'
import React, { useState } from 'react'

type DecimalInputProps = Omit<React.ComponentProps<typeof Input>, 'value' | 'onChange'> & {
  value?: number
  onChange?: (v?: number) => void
}

export function DecimalInput({ value, onChange, ...rest }: DecimalInputProps) {
  const [draft, setDraft] = useState('')
  const [isEditing, setIsEditing] = useState(false)
  const formattedValue = value !== undefined && value !== null ? String(value).replace('.', ',') : ''

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    let s = e.target.value

    s = s.replace(/[^\d.,-]/g, '')

    const isNegative = s.startsWith('-')

    s = s.replace(/-/g, '')

    if (isNegative) {
      s = `-${s}`
    }

    const separatorIndex = s.search(/[.,]/)

    if (separatorIndex !== -1) {
      const integerPart = s.slice(0, separatorIndex)
      const separator = s[separatorIndex]
      const decimalPart = s.slice(separatorIndex + 1).replace(/[.,]/g, '')

      s = `${integerPart}${separator}${decimalPart}`
    }

    setDraft(s)

    if (!s || s === '-') {
      onChange?.(undefined)
      return
    }

    if (s.endsWith(',') || s.endsWith('.')) return

    const parsedValue = Number(s.replace(',', '.'))

    if (!Number.isNaN(parsedValue)) {
      onChange?.(parsedValue)
    }
  }

  return (
    <Input
      {...rest}
      value={isEditing ? draft : formattedValue}
      inputMode='decimal'
      onFocus={(event) => {
        setDraft(formattedValue)
        setIsEditing(true)
        rest.onFocus?.(event)
      }}
      onBlur={(event) => {
        setIsEditing(false)
        rest.onBlur?.(event)
      }}
      onChange={handleChange}
    />
  )
}
