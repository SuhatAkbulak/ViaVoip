import { useState, useEffect } from 'react'
import { ClipboardList, RefreshCw, Plus, CheckCircle2, Trash2 } from 'lucide-react'
import { Button, Card, CardContent, CardHeader, Input, Alert } from '../components/ui'
import {
  createPlannedCall,
  getPlannedCalls,
  markPlannedCallUsed,
  deletePlannedCall,
  deletePlannedCallExpired,
  deletePlannedCallAll,
  type PlannedCallItem,
} from '../api/calls'
import { getVirtualPBXList, type VirtualPBXItem } from '../api/virtualpbx'

function formatDate(iso: string | null) {
  if (!iso) return '—'
  try {
    return new Date(iso).toLocaleString('tr-TR', {
      dateStyle: 'short',
      timeStyle: 'short',
    })
  } catch {
    return iso
  }
}

export default function DirectPlanner() {
  const [pbxList, setPbxList] = useState<VirtualPBXItem[]>([])
  const [sipPbxId, setSipPbxId] = useState<number>(0)
  const [callerNumber, setCallerNumber] = useState('')
  const [targetNumber, setTargetNumber] = useState('')
  const [list, setList] = useState<PlannedCallItem[]>([])
  const [loading, setLoading] = useState(false)
  const [loadingList, setLoadingList] = useState(false)
  const [loadingPbx, setLoadingPbx] = useState(true)
  const [deletingId, setDeletingId] = useState<number | null>(null)
  const [deletingExpired, setDeletingExpired] = useState(false)
  const [deletingAll, setDeletingAll] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState<string | null>(null)

  async function loadList() {
    setLoadingList(true)
    setError(null)
    try {
      const data = await getPlannedCalls()
      setList(data)
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to load list.')
      setList([])
    } finally {
      setLoadingList(false)
    }
  }

  useEffect(() => {
    loadList()
  }, [])

  useEffect(() => {
    let cancelled = false
    setLoadingPbx(true)
    getVirtualPBXList()
      .then((data) => {
        if (!cancelled) {
          setPbxList(data)
          if (data.length > 0 && sipPbxId === 0) setSipPbxId(data[0].id)
        }
      })
      .catch(() => { if (!cancelled) setPbxList([]) })
      .finally(() => { if (!cancelled) setLoadingPbx(false) })
    return () => { cancelled = true }
  }, [])

  useEffect(() => {
    if (pbxList.length > 0 && !pbxList.some((p) => p.id === sipPbxId)) setSipPbxId(pbxList[0].id)
  }, [pbxList, sipPbxId])

  async function handleCreate() {
    if (!callerNumber.trim() || !targetNumber.trim()) {
      setError('Caller and target number are required.')
      return
    }
    if (!sipPbxId || pbxList.length === 0) {
      setError('Please select a SIP (PBX).')
      return
    }
    const selectedPbx = pbxList.find((p) => p.id === sipPbxId)
    setLoading(true)
    setError(null)
    setSuccess(null)
    try {
      const created = await createPlannedCall({
        callerNumber: callerNumber.trim(),
        targetNumber: targetNumber.trim(),
        sipId: sipPbxId,
        sipTrunk: selectedPbx?.trunkName ?? selectedPbx?.host ?? '',
      })
      setSuccess(`Planned call created (Id: ${created.id}). Expires in 1 day.`)
      setCallerNumber('')
      setTargetNumber('')
      await loadList()
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to create.')
    } finally {
      setLoading(false)
    }
  }

  async function handleMarkUsed(id: number) {
    setError(null)
    try {
      await markPlannedCallUsed(id)
      await loadList()
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to mark as used.')
    }
  }

  async function handleDelete(id: number) {
    if (!confirm('Are you sure you want to delete this planned call?')) return
    setDeletingId(id)
    setError(null)
    try {
      await deletePlannedCall(id)
      await loadList()
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to delete.')
    } finally {
      setDeletingId(null)
    }
  }

  async function handleDeleteExpired() {
    setDeletingExpired(true)
    setError(null)
    setSuccess(null)
    try {
      const res = await deletePlannedCallExpired()
      setSuccess(`Deleted ${res.deletedCount} expired record(s).`)
      await loadList()
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to delete expired.')
    } finally {
      setDeletingExpired(false)
    }
  }

  async function handleDeleteAll() {
    if (!confirm('Delete ALL planned calls? This cannot be undone.')) return
    setDeletingAll(true)
    setError(null)
    setSuccess(null)
    try {
      const res = await deletePlannedCallAll()
      setSuccess(`Deleted all: ${res.deletedCount} record(s).`)
      await loadList()
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to delete all.')
    } finally {
      setDeletingAll(false)
    }
  }

  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <ClipboardList className="size-5 text-vg-accent" aria-hidden />
        Direct Planner
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Planned call: create a record so that caller number will call target number. Test area.
      </p>

      <Card>
        <CardHeader className="border-b border-vg-border px-4 py-3 text-sm font-medium text-vg-muted">
          New planned call
        </CardHeader>
        <CardContent className="p-4 space-y-3">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-xs text-vg-muted mb-1">SIP (PBX / Trunk)</label>
              <select
                value={sipPbxId}
                onChange={e => setSipPbxId(Number(e.target.value))}
                disabled={loadingPbx || pbxList.length === 0}
                className="w-full rounded-vg border border-vg-border bg-vg-bg text-vg-fg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-vg-accent focus:border-transparent disabled:opacity-50"
              >
                {loadingPbx && <option value={0}>Loading...</option>}
                {!loadingPbx && pbxList.length === 0 && <option value={0}>No PBX — add in Project Settings</option>}
                {!loadingPbx && pbxList.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.trunkName || p.host || `PBX #${p.id}`} (Id: {p.id})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs text-vg-muted mb-1">Caller number</label>
              <Input
                value={callerNumber}
                onChange={e => setCallerNumber(e.target.value)}
                placeholder="905551234567"
              />
            </div>
            <div>
              <label className="block text-xs text-vg-muted mb-1">Target number</label>
              <Input
                value={targetNumber}
                onChange={e => setTargetNumber(e.target.value)}
                placeholder="905559876543"
              />
            </div>
          </div>
          <Button
            type="button"
            disabled={loading || !sipPbxId || pbxList.length === 0}
            onClick={handleCreate}
            className="bg-vg-accent hover:bg-vg-accent/90"
          >
            {loading ? 'Saving...' : (
              <>
                <Plus className="size-4 mr-1.5 inline" aria-hidden />
                Save planned call
              </>
            )}
          </Button>
          {error && <Alert variant="danger">{error}</Alert>}
          {success && <Alert>{success}</Alert>}
        </CardContent>
      </Card>

      <Card className="mt-6">
        <CardHeader className="border-b border-vg-border px-4 py-3 text-sm font-medium text-vg-muted flex flex-wrap items-center justify-between gap-2">
          <span>Planned calls</span>
          <div className="flex flex-wrap items-center gap-2">
            <Button
              type="button"
              variant="secondary"
              disabled={loadingList || deletingExpired}
              onClick={handleDeleteExpired}
              className="text-amber-600 hover:text-amber-500"
            >
              {deletingExpired ? '...' : 'Delete expired'}
            </Button>
            <Button
              type="button"
              variant="secondary"
              disabled={loadingList || deletingAll}
              onClick={handleDeleteAll}
              className="text-red-600 hover:text-red-500"
            >
              {deletingAll ? '...' : 'Delete all'}
            </Button>
            <Button type="button" variant="secondary" disabled={loadingList} onClick={loadList}>
              {loadingList ? 'Loading...' : (
                <>
                  <RefreshCw className="size-4 mr-1.5 inline" aria-hidden />
                  Refresh
                </>
              )}
            </Button>
          </div>
        </CardHeader>
        <CardContent className="p-4">
          {list.length === 0 && !loadingList && (
            <p className="text-sm text-vg-muted">No records yet. Add a new planned call above.</p>
          )}
          {list.length > 0 && (
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b border-vg-border text-vg-muted text-left">
                    <th className="py-2 pr-2">Id</th>
                    <th className="py-2 pr-2">SIP Trunk</th>
                    <th className="py-2 pr-2">SIP Id</th>
                    <th className="py-2 pr-2">Caller</th>
                    <th className="py-2 pr-2">Target</th>
                    <th className="py-2 pr-2">Created</th>
                    <th className="py-2 pr-2">Expires</th>
                    <th className="py-2 pr-2">Used</th>
                    <th className="py-2 pr-2 w-0">Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {list.map(row => (
                    <tr key={row.id} className="border-b border-vg-border/50">
                      <td className="py-2 pr-2 font-mono">{row.id}</td>
                      <td className="py-2 pr-2 font-mono text-vg-muted">{row.sipTrunk ?? '—'}</td>
                      <td className="py-2 pr-2 font-mono">{row.sipId ?? '—'}</td>
                      <td className="py-2 pr-2 font-mono">{row.callerNumber ?? '—'}</td>
                      <td className="py-2 pr-2 font-mono">{row.targetNumber ?? '—'}</td>
                      <td className="py-2 pr-2 text-vg-muted">{formatDate(row.createdAt)}</td>
                      <td className="py-2 pr-2 text-vg-muted">{formatDate(row.expireAt)}</td>
                      <td className="py-2 pr-2">
                        {row.isUsed ? (
                          <span className="text-green-600 flex items-center gap-1">
                            <CheckCircle2 className="size-4" aria-hidden /> Yes
                          </span>
                        ) : (
                          <span className="text-vg-muted">No</span>
                        )}
                      </td>
                      <td className="py-2 pr-2">
                        <div className="flex items-center gap-1">
                          {!row.isUsed && (
                            <Button
                              type="button"
                              variant="ghost"
                              className="py-1 text-xs"
                              onClick={() => handleMarkUsed(row.id)}
                            >
                              Mark as used
                            </Button>
                          )}
                          <Button
                            type="button"
                            variant="ghost"
                            className="py-1 text-xs text-red-600 hover:text-red-500 hover:bg-red-500/10"
                            disabled={deletingId === row.id}
                            onClick={() => handleDelete(row.id)}
                            title="Delete"
                          >
                            {deletingId === row.id ? '...' : <Trash2 className="size-4" aria-hidden />}
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  )
}
