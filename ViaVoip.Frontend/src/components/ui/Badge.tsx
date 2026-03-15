type Variant = 'default' | 'accent' | 'success' | 'warning' | 'danger'

const base = 'inline-flex items-center rounded px-2 py-0.5 text-xs font-medium'

const variants: Record<Variant, string> = {
  default: 'bg-vg-surface border border-vg-border text-vg-muted',
  accent: 'bg-vg-accent/10 text-vg-accent border border-vg-accent/20',
  success: 'bg-vg-success/10 text-vg-success border border-vg-success/20',
  warning: 'bg-vg-warning/10 text-vg-warning border border-vg-warning/20',
  danger: 'bg-vg-danger/10 text-vg-danger border border-vg-danger/20',
}

export interface BadgeProps extends React.HTMLAttributes<HTMLSpanElement> {
  variant?: Variant
}

export function Badge({
  className = '',
  variant = 'default',
  ...props
}: BadgeProps) {
  return (
    <span
      className={`${base} ${variants[variant]} ${className}`}
      {...props}
    />
  )
}
