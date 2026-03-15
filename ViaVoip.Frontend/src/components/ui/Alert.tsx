type Variant = 'info' | 'success' | 'warning' | 'danger'

const variants: Record<Variant, string> = {
  info: 'border-vg-accent/50 bg-vg-accent/5 text-vg-fg',
  success: 'border-vg-success/50 bg-vg-success/5 text-vg-success',
  warning: 'border-vg-warning/50 bg-vg-warning/5 text-vg-warning',
  danger: 'border-vg-danger/50 bg-vg-danger/5 text-vg-danger',
}

export interface AlertProps extends React.HTMLAttributes<HTMLDivElement> {
  variant?: Variant
}

export function Alert({
  className = '',
  variant = 'info',
  ...props
}: AlertProps) {
  return (
    <div
      role="alert"
      className={`rounded-vg border-l-4 px-3 py-2 text-sm ${variants[variant]} ${className}`}
      {...props}
    />
  )
}
