import { useEffect, useState } from 'react'

export const useDeferredRenderValue = <T,>(value: T | undefined, prepare?: (nextValue: T) => void) => {
  const [deferredValue, setDeferredValue] = useState<T | undefined>()

  useEffect(() => {
    if (value === undefined) return

    prepare?.(value)
    const frameId = window.requestAnimationFrame(() => setDeferredValue(() => value))
    return () => window.cancelAnimationFrame(frameId)
  }, [prepare, value])

  return deferredValue === value ? deferredValue : undefined
}
