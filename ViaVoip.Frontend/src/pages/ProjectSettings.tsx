import { useState, useEffect } from 'react'
import { Settings, Key, RotateCw, Copy, Wifi, Server, CheckCircle, XCircle, Phone } from 'lucide-react'
import { Card, Button } from '../components/ui'
import VirtualPBXSection from '../components/VirtualPBXSection'

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:8812'

type ProjectKeys = { agiApiKey?: string | null; projectApiKey?: string | null; projectSecretKey?: string | null }
type AgiStatusResponse = { ok: boolean; port: number; message: string }

export default function ProjectSettings() {
  const [keysForm, setKeysForm] = useState<ProjectKeys>({ agiApiKey: '', projectApiKey: '', projectSecretKey: '' })
  const [loading, setLoading] = useState(true)
  const [refreshingField, setRefreshingField] = useState<'agi' | 'project' | 'secret' | null>(null)
  const [copiedField, setCopiedField] = useState<'agi' | 'project' | 'secret' | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [agiStatus, setAgiStatus] = useState<AgiStatusResponse | null>(null)
  const [agiLoading, setAgiLoading] = useState(false)

  const TOKEN_KEY = 'viavoip_token'
  const token = () => localStorage.getItem(TOKEN_KEY)
  const auth = () => ({ Authorization: `Bearer ${token()}` })

  useEffect(() => {
    if (!token()) return
    fetchAgiStatus()
    fetch(`${API_BASE}/api/projectsettings/keys`, { headers: auth() })
      .then((r) => (r.ok ? r.json() : null))
      .then((keysData: ProjectKeys | null) => {
        if (keysData) {
          setKeysForm({
            agiApiKey: keysData.agiApiKey ?? '',
            projectApiKey: keysData.projectApiKey ?? '',
            projectSecretKey: keysData.projectSecretKey ?? '',
          })
        }
      })
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  const refreshOneField = (field: 'agi' | 'project' | 'secret') => {
    if (!token()) return
    setError(null)
    setRefreshingField(field)
    fetch(`${API_BASE}/api/projectsettings/keys/regenerate`, {
      method: 'POST',
      headers: { ...auth(), 'Content-Type': 'application/json' },
      body: JSON.stringify({ field }),
    })
      .then((r) => {
        if (!r.ok) throw new Error(r.status === 401 ? 'Auth required' : `Error: ${r.status}`)
        return r.json()
      })
      .then((data: ProjectKeys) => {
        setKeysForm({
          agiApiKey: data.agiApiKey ?? '',
          projectApiKey: data.projectApiKey ?? '',
          projectSecretKey: data.projectSecretKey ?? '',
        })
      })
      .catch((e) => setError(e.message))
      .finally(() => setRefreshingField(null))
  }

  const fetchAgiStatus = () => {
    if (!token()) return
    setAgiLoading(true)
    setAgiStatus(null)
    fetch(`${API_BASE}/api/agi/status`, { headers: auth() })
      .then((r) => (r.ok ? r.json() : null))
      .then((data: AgiStatusResponse | null) => data && setAgiStatus(data))
      .catch(() => setAgiStatus({ ok: false, port: 4573, message: 'Request failed.' }))
      .finally(() => setAgiLoading(false))
  }

  const copyField = (field: 'agi' | 'project' | 'secret') => {
    const key = field === 'agi' ? 'agiApiKey' : field === 'project' ? 'projectApiKey' : 'projectSecretKey'
    const value = keysForm[key] ?? ''
    if (!value) return
    navigator.clipboard.writeText(value).then(
      () => {
        setCopiedField(field)
        setTimeout(() => setCopiedField(null), 1500)
      },
      () => setError('Kopyalama desteklenmiyor')
    )
  }

  const fieldRow = (
    label: string,
    field: 'agi' | 'project' | 'secret',
    value: string,
    onChange: (v: string) => void
  ) => (
    <div className="flex flex-col gap-1.5">
      <label className="text-sm text-vg-muted">{label}</label>
      <div className="flex items-center gap-3">
        <input
          type="password"
          autoComplete="off"
          placeholder={label}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          className="flex-1 min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg placeholder-vg-muted focus:border-vg-accent focus:outline-none focus:ring-1 focus:ring-vg-accent transition-colors text-sm"
        />
        <Button
          type="button"
          variant="secondary"
          onClick={() => refreshOneField(field)}
          disabled={refreshingField !== null}
          title="Refresh from server"
          className="shrink-0 min-h-9 px-3 gap-1.5"
        >
          {refreshingField === field ? (
            <RotateCw className="size-4 shrink-0 animate-spin" aria-hidden />
          ) : (
            <RotateCw className="size-4 shrink-0" aria-hidden />
          )}
          <span className="text-sm">Refresh</span>
        </Button>
        <Button
          type="button"
          variant="secondary"
          onClick={() => copyField(field)}
          disabled={!value}
          title="Copy"
          className="shrink-0 min-h-9 px-3 gap-1.5"
        >
          {copiedField === field ? (
            <span className="text-sm text-green-500">Copied</span>
          ) : (
            <>
              <Copy className="size-4 shrink-0" aria-hidden />
              <span className="text-sm">Copy</span>
            </>
          )}
        </Button>
      </div>
    </div>
  )

  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <Settings className="size-5 text-vg-accent" aria-hidden />
        Project Settings
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Project settings and API keys. Saved to DB when connected.
      </p>

      {error && (
        <Card className="p-4 border-amber-500/50 bg-amber-500/5 text-amber-200 text-sm mb-4">
          {error}
        </Card>
      )}

      {/* AGI server — is port open */}
      <Card className="p-4 mb-6">
        <h2 className="text-sm font-medium text-vg-fg flex items-center gap-2 mb-4">
          <Server className="size-4 text-vg-accent" aria-hidden />
          AGI sunucu (FastAGI)
        </h2>
        <div className="flex flex-wrap items-center gap-3">
          <Button type="button" variant="secondary" onClick={fetchAgiStatus} disabled={agiLoading} className="min-h-9 px-4 gap-1.5 text-sm">
            {agiLoading ? (
              <RotateCw className="size-4 shrink-0 animate-spin" aria-hidden />
            ) : (
              <Wifi className="size-4 shrink-0" aria-hidden />
            )}
            {agiLoading ? 'Checking…' : 'Check port status'}
          </Button>
          {agiStatus && (
            <span className="flex items-center gap-2 text-sm">
              {agiStatus.ok ? (
                <>
                  <CheckCircle className="size-4 text-green-500 shrink-0" aria-hidden />
                  <span className="text-green-500">Port {agiStatus.port} is open</span>
                  <span className="text-vg-muted">— {agiStatus.message}</span>
                </>
              ) : (
                <>
                  <XCircle className="size-4 text-amber-400 shrink-0" aria-hidden />
                  <span className="text-amber-400">Port {agiStatus.port} is closed or unreachable</span>
                  <span className="text-vg-muted">— {agiStatus.message}</span>
                </>
              )}
            </span>
          )}
        </div>
      </Card>

      {/* API Keys — AGI API Key, Project API Key, Project Secret Key */}
      <Card className="p-4 mb-6">
        <h2 className="text-sm font-medium text-vg-fg flex items-center gap-2 mb-4">
          <Key className="size-4 text-vg-accent" aria-hidden />
          API Keys
        </h2>
        {loading && <p className="text-vg-muted text-sm mb-4">Loading…</p>}
        <div className="grid gap-4 max-w-2xl">
          {fieldRow(
            'AGI API Key',
            'agi',
            keysForm.agiApiKey ?? '',
            (v) => setKeysForm((p) => ({ ...p, agiApiKey: v }))
          )}
          {fieldRow(
            'Project API Key',
            'project',
            keysForm.projectApiKey ?? '',
            (v) => setKeysForm((p) => ({ ...p, projectApiKey: v }))
          )}
          {fieldRow(
            'Project Secret Key',
            'secret',
            keysForm.projectSecretKey ?? '',
            (v) => setKeysForm((p) => ({ ...p, projectSecretKey: v }))
          )}
        </div>
      </Card>

      {/* Virtual PBX */}
      <Card className="p-4 mb-6">
        <h2 className="text-sm font-medium text-vg-fg flex items-center gap-2 mb-4">
          <Phone className="size-4 text-vg-accent" aria-hidden />
          Virtual PBX
        </h2>
        <VirtualPBXSection />
      </Card>
    </div>
  )
}
