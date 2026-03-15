import { useState, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import { Database, Wifi, LogIn } from 'lucide-react'
import { Card, Button } from '../components/ui'
import { listWeaviateDbs, createWeaviateDb, testWeaviateConnection, type WeaviateDbItem } from '../api/client'

export default function WeaviateDbs() {
  const navigate = useNavigate()
  const [list, setList] = useState<WeaviateDbItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [form, setForm] = useState({ name: '', host: '', port: 8080, apiKey: '' })
  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [testingId, setTestingId] = useState<number | null>(null)
  const [testResult, setTestResult] = useState<{ id: number; success: boolean; message: string } | null>(null)

  function load() {
    setLoading(true)
    setError(null)
    listWeaviateDbs()
      .then(setList)
      .catch((e) => {
        setError(e instanceof Error ? e.message : 'Failed to load list.')
        setList([])
      })
      .finally(() => setLoading(false))
  }

  useEffect(() => {
    load()
  }, [])

  async function handleTest(row: WeaviateDbItem) {
    const host = (row.host ?? '').trim()
    if (!host) return
    setTestResult(null)
    setTestingId(row.id)
    try {
      const res = await testWeaviateConnection({
        host,
        port: row.port ?? undefined,
        apiKey: row.apiKey ?? undefined,
      })
      setTestResult({ id: row.id, success: res.success, message: res.message })
    } catch (err) {
      setTestResult({ id: row.id, success: false, message: err instanceof Error ? err.message : 'Test failed' })
    } finally {
      setTestingId(null)
    }
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    const host = form.host.trim()
    if (!host) {
      setSubmitError('Host is required.')
      return
    }
    setSubmitError(null)
    setSubmitting(true)
    createWeaviateDb({
      name: form.name.trim() || undefined,
      host,
      port: form.port || undefined,
      apiKey: form.apiKey.trim() || undefined,
    })
      .then(() => {
        setForm({ name: '', host: '', port: 8080, apiKey: '' })
        load()
      })
      .catch((err) => setSubmitError(err instanceof Error ? err.message : 'Failed to add.'))
      .finally(() => setSubmitting(false))
  }

  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-6 flex items-center gap-2">
        <Database className="size-5 text-vg-accent" aria-hidden />
        Vector DBs
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Vector DB connections. Add and list.
      </p>

      <Card className="mb-6 p-4">
        <form onSubmit={handleSubmit} className="flex flex-nowrap items-center gap-3 overflow-x-auto">
          <span className="text-sm font-medium text-vg-fg shrink-0">Add new connection</span>
          <input
            type="text"
            placeholder="Name"
            value={form.name}
            onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))}
            className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg text-sm w-32 shrink-0"
          />
          <input
            type="text"
            placeholder="Host *"
            value={form.host}
            onChange={(e) => setForm((p) => ({ ...p, host: e.target.value }))}
            className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg text-sm min-w-[180px] shrink-0"
          />
          <input
            type="number"
            placeholder="Port"
            value={form.port ?? ''}
            onChange={(e) => setForm((p) => ({ ...p, port: e.target.value ? parseInt(e.target.value, 10) : 8080 }))}
            className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-2 py-2 text-vg-fg text-sm w-20 shrink-0"
          />
          <input
            type="password"
            placeholder="API Key"
            value={form.apiKey}
            onChange={(e) => setForm((p) => ({ ...p, apiKey: e.target.value }))}
            className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg text-sm min-w-[120px] shrink-0"
          />
          <Button type="submit" disabled={submitting} className="min-h-9 px-4 text-sm shrink-0">
            {submitting ? 'Adding…' : 'Add'}
          </Button>
        </form>
        {submitError && <p className="text-sm text-red-400 mt-2">{submitError}</p>}
      </Card>

      <div>
        <h2 className="text-sm font-medium text-vg-muted mb-3">Connections</h2>
        {loading && <p className="text-vg-muted text-sm">Loading…</p>}
        {error && <p className="text-sm text-red-400 mb-2">{error}</p>}
        {!loading && list.length === 0 && !error && (
          <p className="text-vg-muted text-sm">No entries yet. Add one above.</p>
        )}
        {!loading && list.length > 0 && (
          <Card className="overflow-hidden p-0">
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead className="bg-vg-surface border-b border-vg-border text-vg-muted text-left">
                  <tr>
                    <th className="px-4 py-3">Id</th>
                    <th className="px-4 py-3">Name</th>
                    <th className="px-4 py-3">Host</th>
                    <th className="px-4 py-3">Port</th>
                    <th className="px-4 py-3">API Key</th>
                    <th className="px-4 py-3">Status</th>
                    <th className="px-4 py-3">Test</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-vg-border">
                  {list.map((row) => (
                    <tr key={row.id} className="hover:bg-vg-border/30">
                      <td className="px-4 py-3 text-vg-muted">{row.id}</td>
                      <td className="px-4 py-3 text-vg-fg">{row.name ?? '—'}</td>
                      <td className="px-4 py-3 text-vg-fg">{row.host ?? '—'}</td>
                      <td className="px-4 py-3 text-vg-muted">{row.port ?? '—'}</td>
                      <td className="px-4 py-3 text-vg-muted font-mono text-xs max-w-[10rem] truncate">{row.apiKey ? '••••' : '—'}</td>
                      <td className="px-4 py-3 text-vg-muted">{row.status ?? '—'}</td>
                      <td className="px-4 py-3">
                        <Button
                          type="button"
                          variant="secondary"
                          disabled={!row.host?.trim() || testingId !== null}
                          onClick={() => handleTest(row)}
                          className="min-h-8 px-3 text-xs gap-1.5"
                        >
                          {testingId === row.id ? (
                            'Testing…'
                          ) : (
                            <>
                              <Wifi className="size-3.5 shrink-0" aria-hidden />
                              Test
                            </>
                          )}
                        </Button>
                        {testResult?.id === row.id && (
                          <span className={`ml-2 text-xs whitespace-nowrap ${testResult.success ? 'text-green-500' : 'text-amber-400'}`}>
                            {testResult.message}
                          </span>
                        )}
                      </td>
                      <td className="px-4 py-3">
                        <Button
                          type="button"
                          onClick={() => navigate(`/weaviatedbs/${row.id}`)}
                          className="min-h-8 px-3 text-xs gap-1.5"
                        >
                          <LogIn className="size-3.5 shrink-0" aria-hidden />
                          Open
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        )}
      </div>
    </div>
  )
}
