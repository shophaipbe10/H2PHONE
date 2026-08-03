import { useCallback, useState, type Dispatch, type SetStateAction } from 'react'

type InitialValue<T> = T | (() => T)

const resolveInitialValue = <T,>(initialValue: InitialValue<T>) =>
  typeof initialValue === 'function' ? (initialValue as () => T)() : initialValue

export const useLocalStorageState = <T,>(key: string, initialValue: InitialValue<T>) => {
  const [value, setValue] = useState<T>(() => {
    const fallbackValue = resolveInitialValue(initialValue)

    try {
      const savedValue = window.localStorage.getItem(key)
      return savedValue === null ? fallbackValue : JSON.parse(savedValue) as T
    } catch {
      return fallbackValue
    }
  })

  const setStoredValue: Dispatch<SetStateAction<T>> = useCallback((nextValue) => {
    setValue((currentValue) => {
      const resolvedValue = typeof nextValue === 'function'
        ? (nextValue as (previousValue: T) => T)(currentValue)
        : nextValue

      try {
        window.localStorage.setItem(key, JSON.stringify(resolvedValue))
      } catch {
        // Trạng thái React vẫn được cập nhật nếu trình duyệt chặn localStorage.
      }

      return resolvedValue
    })
  }, [key])

  return [value, setStoredValue] as const
}
