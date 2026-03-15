import { forwardRef } from 'react'

const inputClass =
  'w-full rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent transition-colors'

export interface InputProps
  extends React.InputHTMLAttributes<HTMLInputElement> {
  label?: string
  error?: string
}

const Input = forwardRef<HTMLInputElement, InputProps>(
  ({ className = '', label, error, ...props }, ref) => (
    <div className={`w-full ${className}`}>
      {label && (
        <label className="mb-1 block text-sm text-vg-muted">
          {label}
        </label>
      )}
      <input
        ref={ref}
        className={`${inputClass} ${error ? 'border-vg-danger focus:border-vg-danger focus:ring-vg-danger' : ''}`}
        {...props}
      />
      {error && (
        <p className="mt-1 text-xs text-vg-danger">{error}</p>
      )}
    </div>
  )
)
Input.displayName = 'Input'

export { Input }
