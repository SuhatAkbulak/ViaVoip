import { useState, useEffect } from 'react'
import { Phone, Plus, Pencil, Trash2, Wifi, Search } from 'lucide-react'
import { Card, Button } from './ui'

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:8812'
const TOKEN_KEY = 'viavoip_token'

export type VirtualPBX = {
  id: number
  host?: string | null
  username?: string | null
  password?: string | null
  externalNumber?: string | null
  isActive: number
  connectionType?: string | null
  trunkName?: string | null
  outboundContext?: string | null
  sipDomain?: string | null
  createTime?: string | null
}

export default function VirtualPBXSection() {
  const [list, setList] = useState<VirtualPBX[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [host, setHost] = useState('')
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [externalNumber, setExternalNumber] = useState('')
  const [isActive, setIsActive] = useState(0)
  const [saving, setSaving] = useState(false)
  const [testLoading, setTestLoading] = useState(false)
  const [testResult, setTestResult] = useState<{ success: boolean; message: string } | null>(null)
  const [connectionType, setConnectionType] = useState('Ajam')
  const [trunkName, setTrunkName] = useState('')
  const [outboundContext, setOutboundContext] = useState('')
  const [sipDomain, setSipDomain] = useState('')
  const [trunksLoading, setTrunksLoading] = useState(false)
  const [trunksList, setTrunksList] = useState<string[]>([])
  const [trunksError, setTrunksError] = useState<string | null>(null)

  const token = () => localStorage.getItem(TOKEN_KEY)
  const auth = () => ({ Authorization: `Bearer ${token()}` })

  async function load() {
    if (!token()) return
    setLoading(true)
    setError(null)
    try {
      const r = await fetch(`${API_BASE}/api/virtualpbx`, { headers: auth() })
      if (!r.ok) throw new Error(r.status === 401 ? 'Auth required' : `Error: ${r.status}`)
      const data = await r.json()
      setList(data)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    load()
  }, [])

  function openAdd() {
    setEditingId(null)
    setHost('')
    setUsername('')
    setPassword('')
    setExternalNumber('')
    setIsActive(0)
    setConnectionType('Ajam')
    setTrunkName('')
    setOutboundContext('')
    setSipDomain('')
    setTestResult(null)
    setTrunksList([])
    setTrunksError(null)
    setFormOpen(true)
  }

  function openEdit(item: VirtualPBX) {
    setEditingId(item.id)
    setHost(item.host ?? '')
    setUsername(item.username ?? '')
    setPassword(item.password ?? '')
    setExternalNumber(item.externalNumber ?? '')
    setIsActive(item.isActive)
    setConnectionType(item.connectionType ?? 'Ajam')
    setTrunkName(item.trunkName ?? '')
    setOutboundContext(item.outboundContext ?? '')
    setSipDomain(item.sipDomain ?? '')
    setTestResult(null)
    setTrunksList([])
    setTrunksError(null)
    setFormOpen(true)
  }

  function closeForm() {
    setFormOpen(false)
    setEditingId(null)
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    if (!token()) return
    setSaving(true)
    setError(null)
    try {
      if (editingId != null) {
        const r = await fetch(`${API_BASE}/api/virtualpbx/${editingId}`, {
          method: 'PUT',
          headers: { ...auth(), 'Content-Type': 'application/json' },
          body: JSON.stringify({
            host: host || null,
            username: username || null,
            password: password || undefined,
            externalNumber: externalNumber || null,
            isActive,
            connectionType: connectionType || null,
            trunkName: trunkName || null,
            outboundContext: outboundContext || null,
            sipDomain: sipDomain || null,
          }),
        })
        if (!r.ok) throw new Error(r.status === 401 ? 'Auth required' : `Error: ${r.status}`)
      } else {
        const r = await fetch(`${API_BASE}/api/virtualpbx`, {
          method: 'POST',
          headers: { ...auth(), 'Content-Type': 'application/json' },
          body: JSON.stringify({
            host: host || null,
            username: username || null,
            password: password || null,
            externalNumber: externalNumber || null,
            isActive,
            connectionType: connectionType || null,
            trunkName: trunkName || null,
            outboundContext: outboundContext || null,
            sipDomain: sipDomain || null,
          }),
        })
        if (!r.ok) throw new Error(r.status === 401 ? 'Auth required' : `Error: ${r.status}`)
      }
      closeForm()
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Save failed')
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete(id: number) {
    if (!token() || !confirm('Delete this PBX? This cannot be undone.')) return
    setError(null)
    try {
      const r = await fetch(`${API_BASE}/api/virtualpbx/${id}`, { method: 'DELETE', headers: auth() })
      if (!r.ok) throw new Error(r.status === 401 ? 'Auth required' : `Error: ${r.status}`)
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Delete failed')
    }
  }

  async function handleTestConnection() {
    if (!token()) return
    if (!host?.trim()) {
      setTestResult({ success: false, message: 'Enter host.' })
      return
    }
    setTestLoading(true)
    setTestResult(null)
    try {
      const r = await fetch(`${API_BASE}/api/virtualpbx/test`, {
        method: 'POST',
        headers: { ...auth(), 'Content-Type': 'application/json' },
        body: JSON.stringify({
          host: host.trim(),
          username: username || null,
          password: password || null,
          port: 8088,
        }),
      })
      const data = await r.json()
      setTestResult(data)
    } catch (e) {
      setTestResult({ success: false, message: e instanceof Error ? e.message : 'Test failed' })
    } finally {
      setTestLoading(false)
    }
  }

  async function handleDiscoverTrunks() {
    if (!token() || !host?.trim()) {
      setTrunksError('Enter host first.')
      return
    }
    setTrunksLoading(true)
    setTrunksError(null)
    setTrunksList([])
    try {
      const r = await fetch(`${API_BASE}/api/virtualpbx/discover-trunks`, {
        method: 'POST',
        headers: { ...auth(), 'Content-Type': 'application/json' },
        body: JSON.stringify({
          host: host.trim(),
          username: username || null,
          password: password || null,
          port: 8088,
        }),
      })
      const data = await r.json()
      if (data.success && data.trunks?.length) {
        setTrunksList(data.trunks)
        if (!trunkName && data.trunks[0]) setTrunkName(data.trunks[0])
      } else {
        setTrunksError(data.message || 'Could not get trunk list.')
      }
    } catch (e) {
      setTrunksError(e instanceof Error ? e.message : 'Trunk discovery failed')
    } finally {
      setTrunksLoading(false)
    }
  }

  return (
    <>
      {error && (
        <Card className="p-4 border-amber-500/50 bg-amber-500/5 text-amber-200 text-sm mb-4">
          {error}
        </Card>
      )}

      <div className="flex items-center justify-between gap-4 mb-4">
        <Button type="button" onClick={openAdd} className="min-h-9 px-4 gap-1.5 text-sm">
          <Plus className="size-4 shrink-0" aria-hidden />
          Add PBX
        </Button>
      </div>

      {formOpen && (
        <Card className="p-4 mb-6 max-w-2xl">
          <h3 className="text-sm font-medium text-vg-fg mb-4">
            {editingId != null ? 'Edit PBX' : 'New PBX'}
          </h3>
          <form onSubmit={handleSubmit} className="grid gap-4">
            <div className="grid grid-cols-2 gap-4">
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">Host</label>
                <input
                  type="text"
                  value={host}
                  onChange={(e) => setHost(e.target.value)}
                  placeholder="e.g. 192.168.1.10"
                  className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                />
              </div>
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">Username</label>
                <input
                  type="text"
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="username"
                  className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                />
              </div>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">Connection type</label>
                <select
                  value={connectionType}
                  onChange={(e) => setConnectionType(e.target.value)}
                  className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                >
                  <option value="Ari">ARI (Asterisk REST)</option>
                  <option value="Ajam">Ajam (MikoPBX)</option>
                </select>
              </div>
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">Trunk</label>
                <div className="flex gap-2">
                  {trunksList.length > 0 ? (
                    <select
                      value={trunkName}
                      onChange={(e) => setTrunkName(e.target.value)}
                      className="min-h-9 flex-1 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                    >
                      <option value="">— select —</option>
                      {trunksList.map((t) => (
                        <option key={t} value={t}>{t}</option>
                      ))}
                    </select>
                  ) : (
                    <input
                      type="text"
                      value={trunkName}
                      onChange={(e) => setTrunkName(e.target.value)}
                      placeholder="Discover or type"
                      className="min-h-9 flex-1 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                    />
                  )}
                  <Button
                    type="button"
                    variant="secondary"
                    onClick={handleDiscoverTrunks}
                    disabled={trunksLoading || !host?.trim()}
                    className="min-h-9 px-4 shrink-0 gap-1.5"
                    title="Fetch trunk list"
                  >
                    {trunksLoading ? '…' : <Search className="size-4" aria-hidden />}
                    Discover
                  </Button>
                </div>
                {trunksError && <span className="text-amber-400 text-xs">{trunksError}</span>}
              </div>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">Outbound context (optional)</label>
                <input
                  type="text"
                  value={outboundContext}
                  onChange={(e) => setOutboundContext(e.target.value)}
                  placeholder="e.g. from-internal"
                  className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                />
              </div>
              <div className="flex flex-col gap-1.5">
                <label className="text-sm text-vg-muted">SIP domain (optional)</label>
                <input
                  type="text"
                  value={sipDomain}
                  onChange={(e) => setSipDomain(e.target.value)}
                  placeholder="e.g. sip.netgsm.com.tr"
                  className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm"
                />
              </div>
            </div>
            <div className="flex flex-col gap-1.5">
              <label className="text-sm text-vg-muted">External number (masking)</label>
              <input
                type="text"
                value={externalNumber}
                onChange={(e) => setExternalNumber(e.target.value)}
                placeholder="e.g. 0850XXXXXXX"
                className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm max-w-md"
              />
            </div>
            <div className="flex flex-col gap-1.5">
              <label className="text-sm text-vg-muted">Password {editingId != null && '(leave blank to keep)'}</label>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="••••••••"
                className="min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent text-sm max-w-md"
              />
            </div>
            <div className="flex items-center gap-2">
              <input
                type="checkbox"
                id="pbx-isActive"
                checked={isActive === 1}
                onChange={(e) => setIsActive(e.target.checked ? 1 : 0)}
                className="rounded border-vg-border"
              />
              <label htmlFor="pbx-isActive" className="text-sm text-vg-fg">Active</label>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <Button type="submit" disabled={saving} className="min-h-9 px-4 text-sm">
                {saving ? 'Saving…' : 'Save'}
              </Button>
              <Button
                type="button"
                variant="secondary"
                onClick={handleTestConnection}
                disabled={testLoading || !host?.trim()}
                className="min-h-9 px-4 text-sm gap-1.5"
              >
                {testLoading ? 'Testing…' : (
                  <>
                    <Wifi className="size-4 shrink-0" aria-hidden />
                    Test connection
                  </>
                )}
              </Button>
              <Button type="button" variant="ghost" onClick={closeForm} className="min-h-9 px-4 text-sm">
                Cancel
              </Button>
              {testResult && (
                <span className={`text-sm ${testResult.success ? 'text-green-500' : 'text-amber-400'}`}>
                  {testResult.message}
                </span>
              )}
            </div>
          </form>
        </Card>
      )}

      <Card className="p-4">
        {loading ? (
          <p className="text-vg-muted text-sm">Loading…</p>
        ) : list.length === 0 ? (
          <p className="text-vg-muted text-sm">No PBX added yet. Use &quot;Add PBX&quot; to add one.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-vg-border text-vg-muted text-left">
                  <th className="pb-2 pr-4 font-medium">Host</th>
                  <th className="pb-2 pr-4 font-medium">User</th>
                  <th className="pb-2 pr-4 font-medium">Type</th>
                  <th className="pb-2 pr-4 font-medium">Trunk</th>
                  <th className="pb-2 pr-4 font-medium">External #</th>
                  <th className="pb-2 pr-4 font-medium">Status</th>
                  <th className="pb-2 pr-4 font-medium">Created</th>
                  <th className="pb-2 text-right font-medium">Actions</th>
                </tr>
              </thead>
              <tbody>
                {list.map((item) => (
                  <tr key={item.id} className="border-b border-vg-border/50">
                    <td className="py-3 pr-4 text-vg-fg">{item.host ?? '—'}</td>
                    <td className="py-3 pr-4 text-vg-fg">{item.username ?? '—'}</td>
                    <td className="py-3 pr-4 text-vg-muted text-xs">{item.connectionType ?? '—'}</td>
                    <td className="py-3 pr-4 text-vg-fg text-xs">{item.trunkName ?? '—'}</td>
                    <td className="py-3 pr-4 text-vg-fg">{item.externalNumber ?? '—'}</td>
                    <td className="py-3 pr-4">
                      <span className={item.isActive === 1 ? 'text-green-500' : 'text-vg-muted'}>
                        {item.isActive === 1 ? 'Active' : 'Inactive'}
                      </span>
                    </td>
                    <td className="py-3 pr-4 text-vg-muted">
                      {item.createTime ? new Date(item.createTime).toLocaleString() : '—'}
                    </td>
                    <td className="py-3 text-right">
                      <div className="flex justify-end gap-1">
                        <Button
                          type="button"
                          variant="ghost"
                          onClick={() => openEdit(item)}
                          className="min-h-8 px-2"
                          title="Edit"
                        >
                          <Pencil className="size-4" aria-hidden />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          onClick={() => handleDelete(item.id)}
                          className="min-h-8 px-2 text-vg-danger hover:bg-vg-danger/10"
                          title="Delete"
                        >
                          <Trash2 className="size-4" aria-hidden />
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </>
  )
}
