import { PhoneCall } from 'lucide-react'

export default function AllCalls() {
  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <PhoneCall className="size-5 text-vg-accent" aria-hidden />
        All Calls
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Call list and logs. This page will show data when SQL Server is available.
      </p>
      <div className="rounded-vg border border-vg-border bg-vg-surface p-6 text-vg-muted text-sm">
        No data yet. Call records will appear here after the backend is connected.
      </div>
    </div>
  )
}
