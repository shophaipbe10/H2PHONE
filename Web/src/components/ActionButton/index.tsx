import type { ButtonHTMLAttributes, ReactNode } from 'react'

type ActionButtonProps = Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> & {
  children?: ReactNode
  icon?: ReactNode
  size?: 'sm' | 'md'
  iconPosition?: 'left' | 'right'
  htmlType?: 'button' | 'submit' | 'reset'
  variant?: 'primary' | 'secondary' | 'success' | 'warning' | 'danger' | 'neutral'
  loading?: boolean
  responsiveIconOnly?: boolean
}

const variants = {
  primary: { background: 'linear-gradient(135deg, #2563eb 0%, #1d4ed8 100%)', color: '#fff', shadow: '37, 99, 235' },
  secondary: { background: 'linear-gradient(135deg, #0ea5e9 0%, #0284c7 100%)', color: '#fff', shadow: '14, 165, 233' },
  success: { background: 'linear-gradient(135deg, #10b981 0%, #059669 100%)', color: '#fff', shadow: '16, 185, 129' },
  warning: { background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)', color: '#fff', shadow: '245, 158, 11' },
  danger: { background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)', color: '#fff', shadow: '239, 68, 68' },
  neutral: { background: 'linear-gradient(135deg, #f8fafc 0%, #e2e8f0 100%)', color: '#334155', shadow: '148, 163, 184' },
} as const

export default function ActionButton({
  children,
  icon,
  iconPosition = 'left',
  className = '',
  size = 'md',
  htmlType = 'button',
  variant = 'primary',
  loading = false,
  responsiveIconOnly = false,
  ...props
}: ActionButtonProps) {
  const sizeClass = size === 'sm' ? 'h-8 px-3 text-xs' : 'h-10 px-3 text-sm md:px-4'
  const variantStyle = variants[variant]
  const disabled = props.disabled || loading

  return (
    <button
      {...props}
      type={htmlType}
      disabled={disabled}
      className={[
        'flex shrink-0 cursor-pointer items-center justify-center gap-2 rounded-lg font-medium transition-all',
        'disabled:cursor-not-allowed disabled:opacity-60',
        sizeClass,
        responsiveIconOnly ? '!w-10 !p-0 lg:!w-auto lg:!px-4' : '',
        className,
      ].join(' ')}
      style={{
        background: variantStyle.background,
        color: variantStyle.color,
        boxShadow: `0 4px 12px rgba(${variantStyle.shadow}, 0.3)`,
        transform: 'translateY(0px)',
        ...props.style,
      }}
      onMouseEnter={(event) => {
        props.onMouseEnter?.(event)

        if (disabled) {
          return
        }

        event.currentTarget.style.transform = 'translateY(-1px)'

        event.currentTarget.style.boxShadow = `0 8px 20px rgba(${variantStyle.shadow}, 0.36)`
      }}
      onMouseLeave={(event) => {
        props.onMouseLeave?.(event)

        if (disabled) {
          return
        }

        event.currentTarget.style.transform = 'translateY(0px)'

        event.currentTarget.style.boxShadow = `0 4px 12px rgba(${variantStyle.shadow}, 0.3)`
      }}
    >
      {loading ? (
        <span className="h-4 w-4 animate-spin rounded-full border-2 border-current border-r-transparent" />
      ) : (
        icon && iconPosition === 'left' && <span className="flex h-4 w-4 shrink-0 items-center justify-center leading-none">{icon}</span>
      )}

      {children !== undefined && children !== null && children !== false && (
        <span className={responsiveIconOnly ? 'hidden min-w-0 lg:inline' : 'min-w-0'}>{children}</span>
      )}

      {!loading && icon && iconPosition === 'right' && (
        <span className="flex h-4 w-4 shrink-0 items-center justify-center leading-none">{icon}</span>
      )}
    </button>
  )
}
