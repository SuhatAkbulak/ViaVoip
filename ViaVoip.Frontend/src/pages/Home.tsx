import { Link } from 'react-router-dom'
import { Card } from '../components/ui'

export default function Home() {
  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2">Home</h1>
      <p className="text-vg-muted text-sm mb-6">
        ViaVoip dashboard. Use the menu to manage Weaviate data and other settings.
      </p>
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Link to="/calls" className="block">
          <Card className="p-4 transition-colors hover:border-vg-accent/40">
            <span className="font-medium text-vg-accent">All Calls</span>
            <p className="text-vg-muted text-sm mt-1">Call list and logs</p>
          </Card>
        </Link>
        <Link to="/routing" className="block">
          <Card className="p-4 transition-colors hover:border-vg-accent/40">
            <span className="font-medium text-vg-accent">Calls to Route</span>
            <p className="text-vg-muted text-sm mt-1">Calls pending routing</p>
          </Card>
        </Link>
        <Link to="/project-settings" className="block">
          <Card className="p-4 transition-colors hover:border-vg-accent/40">
            <span className="font-medium text-vg-accent">Project Settings</span>
            <p className="text-vg-muted text-sm mt-1">Project settings (keys, AGI, Weaviate)</p>
          </Card>
        </Link>
        <Link to="/weaviatedbs" className="block">
          <Card className="p-4 transition-colors hover:border-vg-accent/40">
            <span className="font-medium text-vg-accent">Vector DBs</span>
            <p className="text-vg-muted text-sm mt-1">Weaviate connection list</p>
          </Card>
        </Link>
      </div>
    </div>
  )
}
