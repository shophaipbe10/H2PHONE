import type { FormInstance } from 'antd'

type FormValidateError = {
  errorFields: Array<{
    name?: Array<string | number>
  }>
}

export const isFormValidateError = (error: any) => {
  return Array.isArray(error?.errorFields)
}

type ScrollToFirstErrorParams = {
  error?: any
  form: FormInstance
  scrollBody?: HTMLElement | null
  offset?: number
  delay?: number
}

export const scrollTop = ({ delay = 0, scrollBodyRef }: { delay?: number; scrollBodyRef: React.RefObject<HTMLDivElement | null> }) => {
  setTimeout(() => {
    scrollBodyRef.current?.scrollTo({ top: delay, behavior: 'smooth' })
  }, 0)
}

export const scrollToFirstError = ({ error, form, scrollBody, offset = 80, delay = 150 }: ScrollToFirstErrorParams) => {
  setTimeout(() => {
    if (scrollBody) {
      const firstErrorEl = scrollBody.querySelector('.ant-form-item-has-error') as HTMLElement | null

      if (firstErrorEl) {
        const bodyRect = scrollBody.getBoundingClientRect()
        const errorRect = firstErrorEl.getBoundingClientRect()

        scrollBody.scrollTo({
          top: scrollBody.scrollTop + errorRect.top - bodyRect.top - offset,
          behavior: 'smooth',
        })

        const input = firstErrorEl.querySelector('input, textarea, .ant-select-selector, .ant-picker, .ant-upload') as HTMLElement | null

        input?.focus?.()

        return
      }
    }

    const firstErrorName = error?.errorFields?.[0]?.name

    if (firstErrorName) {
      form.scrollToField(firstErrorName, {
        behavior: 'smooth',
        block: 'center',
        focus: true,
      })
    }
  }, delay)
}
