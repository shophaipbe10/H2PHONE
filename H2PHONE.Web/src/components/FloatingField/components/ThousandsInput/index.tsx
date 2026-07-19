import { Input } from 'antd'
import React, { useEffect, useRef, useState } from 'react'

function formatDotGroup(n?: number | string) {
  if (n === undefined || n === null || n === '') return ''
  const s = String(n).replace(/\D/g, '')
  return s.replace(/\B(?=(\d{3})+(?!\d))/g, '.')
}
function parseDigits(n?: string) {
  if (!n) return undefined
  const digits = n.replace(/\D/g, '')
  return digits === '' ? undefined : Number(digits)
}

type ThousandsInputProps = Omit<React.ComponentProps<typeof Input>, 'value' | 'onChange'> & {
  value?: number | string
  onChange?: (v?: number) => void
}

export function ThousandsInput({ value, onChange, placeholder, className, disabled, ...rest }: ThousandsInputProps) {
  const [display, setDisplay] = useState(formatDotGroup(value))
  const inputRef = useRef<any>(null)

  useEffect(() => {
    setDisplay(formatDotGroup(value))
  }, [value])

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const raw = e.target.value ?? ''
    const caret = e.target.selectionStart ?? raw.length
    const digitsLeft = raw.slice(0, caret).replace(/\D/g, '').length

    const digits = raw.replace(/\D/g, '')
    const next = formatDotGroup(digits)
    setDisplay(next)
    onChange?.(parseDigits(digits))

    requestAnimationFrame(() => {
      const el: HTMLInputElement | undefined =
        (inputRef.current && (inputRef.current.input as HTMLInputElement)) || (inputRef.current as HTMLInputElement)

      if (!el) return
      let seen = 0
      let pos = 0

      if (digitsLeft <= 0) {
        pos = 0
      } else {
        while (pos < next.length) {
          if (/\d/.test(next[pos])) {
            seen++
            if (seen === digitsLeft) {
              pos += 1
              break
            }
          }
          pos++
        }
        if (seen < digitsLeft) pos = next.length
      }

      try {
        el.setSelectionRange(pos, pos)
      } catch {}
    })
  }

  return (
    <Input
      {...rest}
      ref={inputRef}
      disabled={disabled}
      inputMode='numeric'
      pattern='[0-9]*'
      placeholder={placeholder}
      className={className}
      value={display}
      onChange={handleChange}
    />
  )
}
