import { PhoneForwarded } from 'lucide-react'

export default function RoutingCalls() {
  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <PhoneForwarded className="size-5 text-vg-accent" aria-hidden />
        Calls to Route
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Calls pending routing or in queue. List will appear here when backend is ready.
      </p>
      <div className="rounded-vg border border-vg-border bg-vg-surface p-6 text-vg-muted text-sm">
        No data yet. Call records to be routed will be listed here.
      </div>
    </div>
  )
}
