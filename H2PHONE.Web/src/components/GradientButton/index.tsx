import type { ButtonHTMLAttributes, ReactNode } from 'react'

type GradientButtonProps = Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> & {
  children?: ReactNode
  icon?: ReactNode
  size?: 'sm' | 'md'
  iconPosition?: 'left' | 'right'
  htmlType?: 'button' | 'submit' | 'reset'
  variant?: 'primary' | 'secondary' | 'success' | 'warning' | 'danger' | 'neutral'
  loading?: boolean
}

const variants = {
  primary: { background: 'linear-gradient(135deg, #2563eb 0%, #1d4ed8 100%)', color: '#fff', shadow: '37, 99, 235' },
  secondary: { background: 'linear-gradient(135deg, #0ea5e9 0%, #0284c7 100%)', color: '#fff', shadow: '14, 165, 233' },
  success: { background: 'linear-gradient(135deg, #10b981 0%, #059669 100%)', color: '#fff', shadow: '16, 185, 129' },
  warning: { background: 'linear-gradient(135deg, #f59e0b 0%, #d97706 100%)', color: '#fff', shadow: '245, 158, 11' },
  danger: { background: 'linear-gradient(135deg, #ef4444 0%, #dc2626 100%)', color: '#fff', shadow: '239, 68, 68' },
  neutral: { background: 'linear-gradient(135deg, #f8fafc 0%, #e2e8f0 100%)', color: '#334155', shadow: '148, 163, 184' },
} as const

export default function GradientButton({
  children,
  icon,
  iconPosition = 'left',
  className = '',
  size = 'md',
  htmlType = 'button',
  variant = 'primary',
  loading = false,
  ...props
}: GradientButtonProps) {
  const sizeClass = size === 'sm' ? 'px-3 py-1.5 text-xs' : 'px-3 py-1.5 text-xs md:px-4 md:py-2 md:text-sm'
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
        icon && iconPosition === 'left' && <span className="flex items-center">{icon}</span>
      )}

      {children !== undefined && children !== null && children !== false && <span>{children}</span>}

      {!loading && icon && iconPosition === 'right' && <span className="flex items-center">{icon}</span>}
    </button>
  )
}
