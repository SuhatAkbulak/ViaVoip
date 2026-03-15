import { forwardRef } from 'react'

const cardClass =
  'rounded-vg-lg border border-vg-border bg-vg-surface shadow-vg'

export interface CardProps extends React.HTMLAttributes<HTMLDivElement> {
  as?: 'div' | 'section' | 'article'
}

const Card = forwardRef<HTMLDivElement, CardProps>(
  ({ className = '', as: Tag = 'div', ...props }, ref) => (
    <Tag
      ref={ref}
      className={`${cardClass} ${className}`}
      {...props}
    />
  )
)
Card.displayName = 'Card'

const CardHeader = forwardRef<
  HTMLDivElement,
  React.HTMLAttributes<HTMLDivElement>
>(({ className = '', ...props }, ref) => (
  <div
    ref={ref}
    className={`border-b border-vg-border px-4 py-3 ${className}`}
    {...props}
  />
))
CardHeader.displayName = 'CardHeader'

const CardContent = forwardRef<
  HTMLDivElement,
  React.HTMLAttributes<HTMLDivElement>
>(({ className = '', ...props }, ref) => (
  <div ref={ref} className={`p-4 ${className}`} {...props} />
))
CardContent.displayName = 'CardContent'

export { Card, CardHeader, CardContent }
