import { forwardRef } from 'react'

type Variant = 'primary' | 'secondary' | 'ghost' | 'danger'

const base =
  'inline-flex items-center justify-center rounded-vg px-4 py-2 text-sm font-medium transition-colors focus:outline-none focus:ring-2 focus:ring-vg-accent focus:ring-offset-2 focus:ring-offset-vg-bg disabled:opacity-50 disabled:pointer-events-none'

const variants: Record<Variant, string> = {
  primary:
    'bg-vg-accent text-white hover:bg-vg-accent-hover',
  secondary:
    'bg-vg-surface border border-vg-border text-vg-fg hover:bg-[#262626]',
  ghost:
    'text-vg-muted hover:bg-vg-surface hover:text-vg-fg',
  danger:
    'bg-vg-danger/10 text-vg-danger hover:bg-vg-danger/20 border border-vg-danger/30',
}

export interface ButtonProps
  extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant
}

const Button = forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className = '', variant = 'primary', ...props }, ref) => (
    <button
      ref={ref}
      className={`${base} ${variants[variant]} ${className}`}
      {...props}
    />
  )
)
Button.displayName = 'Button'

export { Button }
