import { useState, useEffect, useRef } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import { Database, ArrowLeft, Upload, FileJson, ChevronRight, ChevronDown, Check } from 'lucide-react'
import { Card, Button } from '../components/ui'
import { getWeaviateDb, writeWeaviateObjects, type WeaviateDbItem } from '../api/client'

const MAX_TREE_ITEMS = 8

function parseJsonFile(text: string): Record<string, unknown>[] {
  const trimmed = text.trim()
  if (!trimmed) return []
  if (trimmed.startsWith('[')) {
    const arr = JSON.parse(trimmed) as unknown[]
    return Array.isArray(arr) ? arr.filter((x): x is Record<string, unknown> => x != null && typeof x === 'object' && !Array.isArray(x)) : []
  }
  const lines = trimmed.split(/\r?\n/).filter((l) => l.trim())
  const out: Record<string, unknown>[] = []
  for (const line of lines) {
    try {
      const obj = JSON.parse(line) as unknown
      if (obj != null && typeof obj === 'object' && !Array.isArray(obj)) out.push(obj as Record<string, unknown>)
    } catch {
      // skip invalid lines
    }
  }
  return out
}

function getAllKeys(objects: Record<string, unknown>[]): string[] {
  const set = new Set<string>()
  for (const o of objects) for (const k of Object.keys(o)) set.add(k)
  return Array.from(set).sort()
}

/** Tüm path'leri toplar (iç içe dahil). Örn: ["name", "address.city", "address.zip", "tags"] */
function getAllPathsFromObject(obj: unknown, prefix = ''): string[] {
  if (obj === null) return prefix ? [prefix] : []
  if (typeof obj !== 'object') return prefix ? [prefix] : []
  if (Array.isArray(obj)) return prefix ? [prefix] : []
  const o = obj as Record<string, unknown>
  if (Object.keys(o).length === 0) return prefix ? [prefix] : []
  return Object.entries(o).flatMap(([k, v]) => getAllPathsFromObject(v, prefix ? `${prefix}.${k}` : k))
}

/** Objede path'e göre değer döner. "address.city" -> obj.address?.city */
function getValueAtPath(obj: Record<string, unknown>, path: string): unknown {
  const parts = path.split('.')
  let current: unknown = obj
  for (const p of parts) {
    if (current == null || typeof current !== 'object') return undefined
    current = (current as Record<string, unknown>)[p]
  }
  return current
}

function valuePreview(v: unknown): string {
  if (v == null) return '—'
  if (typeof v === 'string') return v.length > 40 ? v.slice(0, 40) + '…' : v
  if (typeof v === 'object') return Array.isArray(v) ? `[${v.length} items]` : `{${Object.keys(v).length} keys}`
  return String(v)
}

type TreeRowProps = {
  label: string
  value: unknown
  depth: number
  path: string
  schemaKeys: Record<string, boolean>
  onToggleKey?: (path: string) => void
}

function TreeRow({ label, value, depth, path, schemaKeys, onToggleKey }: TreeRowProps) {
  const [open, setOpen] = useState(false)
  const isObject = value != null && typeof value === 'object' && !Array.isArray(value)
  const isArray = Array.isArray(value)
  const hasChildren = isObject && Object.keys(value as object).length > 0
  const canExpand = hasChildren || isArray
  const isLeaf = !canExpand || isArray
  const isToggleable = onToggleKey != null && (isLeaf || (isObject && Object.keys(value as object).length === 0))
  const isSelected = schemaKeys[path] ?? false

  const handleClick = () => {
    if (isToggleable) onToggleKey(path)
    else if (canExpand) setOpen((o) => !o)
  }

  return (
    <div className="select-none">
      <div
        style={{ paddingLeft: depth * 16 }}
        className={`flex items-center gap-1 py-1 px-2 rounded-vg text-sm cursor-pointer min-h-8 ${
          isSelected ? 'bg-vg-accent/20 text-vg-accent ring-1 ring-vg-accent/40' : 'hover:bg-vg-border/40 text-vg-fg'
        }`}
        onClick={handleClick}
      >
        {canExpand && !isToggleable ? (
          open ? <ChevronDown className="size-4 shrink-0 text-vg-muted" /> : <ChevronRight className="size-4 shrink-0 text-vg-muted" />
        ) : isToggleable ? (
          <span className="w-4 shrink-0 flex items-center justify-center">
            {isSelected ? <Check className="size-3.5 text-vg-accent" /> : <span className="size-3.5 rounded border border-vg-border" />}
          </span>
        ) : (
          <span className="w-4 shrink-0" />
        )}
        <span className="text-vg-muted shrink-0">{label}:</span>
        <span className="truncate text-vg-fg/90">{valuePreview(value)}</span>
      </div>
      {open && canExpand && isObject && (
        <div>
          {Object.entries(value as Record<string, unknown>).map(([k, v]) => (
            <TreeRow
              key={path + '.' + k}
              label={k}
              value={v}
              depth={depth + 1}
              path={path ? `${path}.${k}` : k}
              schemaKeys={schemaKeys}
              onToggleKey={onToggleKey}
            />
          ))}
        </div>
      )}
      {open && canExpand && isArray && (
        <div>
          {(value as unknown[]).slice(0, 5).map((v, i) => (
            <TreeRow
              key={path + '.[' + i + ']'}
              label={`[${i}]`}
              value={v}
              depth={depth + 1}
              path={`${path}.${i}`}
              schemaKeys={schemaKeys}
              onToggleKey={onToggleKey}
            />
          ))}
          {(value as unknown[]).length > 5 && (
            <div style={{ paddingLeft: (depth + 1) * 16 }} className="py-1 px-2 text-vg-muted text-sm">
              … +{(value as unknown[]).length - 5} more
            </div>
          )}
        </div>
      )}
    </div>
  )
}

export default function WeaviateDbDetail() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [db, setDb] = useState<WeaviateDbItem | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [parsedObjects, setParsedObjects] = useState<Record<string, unknown>[]>([])
  const [className, setClassName] = useState('')
  const [selectedItemIndex, setSelectedItemIndex] = useState<number | null>(null)
  const [schemaKeys, setSchemaKeys] = useState<Record<string, boolean>>({})
  const [parseError, setParseError] = useState<string | null>(null)
  const [writing, setWriting] = useState(false)
  const [writeResult, setWriteResult] = useState<{ success: boolean; message: string } | null>(null)

  const numId = id ? parseInt(id, 10) : NaN
  const isValidId = !Number.isNaN(numId)

  useEffect(() => {
    if (!isValidId) {
      setError('Invalid ID')
      setLoading(false)
      return
    }
    setLoading(true)
    setError(null)
    getWeaviateDb(numId)
      .then(setDb)
      .catch((e) => {
        setError(e instanceof Error ? e.message : 'Failed to load.')
        setDb(null)
      })
      .finally(() => setLoading(false))
  }, [numId, isValidId])

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    e.target.value = ''
    setParseError(null)
    setWriteResult(null)
    if (!file) return
    const reader = new FileReader()
    reader.onload = () => {
      try {
        const text = String(reader.result ?? '')
        const objects = parseJsonFile(text)
        if (objects.length === 0) {
          setParseError('No valid JSON objects found. Use a JSON array or JSONL (one object per line).')
          setParsedObjects([])
          setClassName('')
          return
        }
        setParsedObjects(objects)
        const keys = getAllKeys(objects)
        const initialClassName = keys[0] ? keys[0].charAt(0).toUpperCase() + keys[0].slice(1) : 'Import'
        setClassName(initialClassName)
        setSelectedItemIndex(0)
        const paths = getAllPathsFromObject(objects[0])
        setSchemaKeys(paths.reduce<Record<string, boolean>>((acc, p) => ({ ...acc, [p]: false }), {}))
      } catch (err) {
        setParseError(err instanceof Error ? err.message : 'Invalid JSON')
        setParsedObjects([])
        setClassName('')
      }
    }
    reader.readAsText(file, 'utf-8')
  }

  function pickSchemaFromObject(obj: Record<string, unknown>): Record<string, unknown> {
    const out: Record<string, unknown> = {}
    for (const path of Object.keys(schemaKeys)) {
      if (!schemaKeys[path]) continue
      const v = getValueAtPath(obj, path)
      const weaviateKey = path.replace(/\./g, '_')
      if (v == null) out[weaviateKey] = ''
      else if (typeof v === 'object') out[weaviateKey] = JSON.stringify(v)
      else out[weaviateKey] = v
    }
    return out
  }

  async function handleWrite() {
    if (!isValidId || !db || parsedObjects.length === 0 || !className.trim()) return
    const activeKeys = Object.keys(schemaKeys).filter((k) => schemaKeys[k])
    if (activeKeys.length === 0) {
      setWriteResult({ success: false, message: 'Select at least one property in schema.' })
      return
    }
    setWriteResult(null)
    setWriting(true)
    try {
      const objects = parsedObjects.map((o) => pickSchemaFromObject(o))
      const res = await writeWeaviateObjects(numId, {
        className: className.trim(),
        objects,
      })
      setWriteResult({ success: true, message: `Wrote ${res.writtenCount} object(s) to Weaviate.` })
    } catch (err) {
      setWriteResult({ success: false, message: err instanceof Error ? err.message : 'Write failed.' })
    } finally {
      setWriting(false)
    }
  }

  function selectItem(index: number) {
    setSelectedItemIndex(index)
    const item = parsedObjects[index]
    if (item) {
      const paths = getAllPathsFromObject(item)
      setSchemaKeys(paths.reduce<Record<string, boolean>>((acc, p) => ({ ...acc, [p]: false }), {}))
    }
  }

  if (loading) {
    return (
      <div>
        <p className="text-vg-muted text-sm">Loading…</p>
      </div>
    )
  }
  if (error || !db) {
    return (
      <div>
        <p className="text-sm text-red-400 mb-2">{error ?? 'Not found'}</p>
        <Button type="button" variant="secondary" onClick={() => navigate('/weaviatedbs')}>
          Back to list
        </Button>
      </div>
    )
  }

  const treeItems = parsedObjects.slice(0, MAX_TREE_ITEMS)
  const schemaKeyList = Object.keys(schemaKeys).sort()

  return (
    <div>
      <div className="flex items-center gap-4 mb-6">
        <Button
          type="button"
          variant="ghost"
          onClick={() => navigate('/weaviatedbs')}
          className="gap-1.5 text-vg-muted hover:text-vg-fg"
        >
          <ArrowLeft className="size-4" aria-hidden />
          Back
        </Button>
      </div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <Database className="size-5 text-vg-accent" aria-hidden />
        {db.name || `Vector DB #${db.id}`}
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        {db.host ?? ''}{db.port != null ? `:${db.port}` : ''}
      </p>

      <Card className="p-6 mb-6">
        <p className="text-sm font-medium text-vg-fg mb-2">Import data</p>
        <p className="text-vg-muted text-sm mb-4">
          Upload a JSON array or JSONL file (MongoDB export or one JSON object per line). We parse it into a template and write objects to this Weaviate DB.
        </p>
        <input
          ref={fileInputRef}
          type="file"
          accept=".json,.jsonl,application/json"
          className="hidden"
          onChange={handleFileChange}
        />
        <Button
          type="button"
          variant="secondary"
          onClick={() => fileInputRef.current?.click()}
          className="gap-2"
        >
          <Upload className="size-4" aria-hidden />
          Choose JSON or JSONL file
        </Button>
        {parseError && <p className="text-sm text-red-400 mt-2">{parseError}</p>}
      </Card>

      {parsedObjects.length > 0 && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-6">
          <Card className="p-4">
            <h2 className="text-sm font-medium text-vg-fg mb-2">Items (click to set schema)</h2>
            <p className="text-vg-muted text-xs mb-3">
              First {treeItems.length} of {parsedObjects.length} — click an item to use its shape as schema.
            </p>
            <div className="border border-vg-border rounded-vg overflow-hidden max-h-[320px] overflow-y-auto">
              {treeItems.map((obj, i) => {
                const isActive = selectedItemIndex === i
                return (
                  <div
                    key={i}
                    className={`border-b border-vg-border/50 last:border-0 transition-colors ${
                      isActive ? 'bg-vg-accent/10 ring-1 ring-vg-accent/60 ring-inset' : ''
                    }`}
                  >
                    <div
                      className={`flex items-center gap-2 py-2 px-2 cursor-pointer min-h-10 text-sm font-medium ${
                        isActive ? 'bg-vg-accent/15 text-vg-accent' : 'hover:bg-vg-border/30 text-vg-fg'
                      }`}
                      onClick={() => selectItem(i)}
                    >
                      {isActive ? (
                        <ChevronDown className="size-4 shrink-0 text-vg-accent" />
                      ) : (
                        <ChevronRight className="size-4 shrink-0 text-vg-muted" />
                      )}
                      <span>Item {i + 1}</span>
                      {isActive && (
                        <span className="ml-auto text-[10px] uppercase tracking-wide text-vg-accent/90 font-normal px-1.5 py-0.5 rounded bg-vg-accent/20">
                          Schema source
                        </span>
                      )}
                    </div>
                    {isActive && (
                      <div className="pb-2 pt-0.5">
                        <p className="text-vg-muted text-xs px-2 mb-1.5">Click a key (including nested) to include in schema</p>
                        {Object.entries(obj).map(([k, v]) => (
                          <TreeRow
                            key={k}
                            label={k}
                            value={v}
                            depth={1}
                            path={k}
                            schemaKeys={schemaKeys}
                            onToggleKey={(p) => setSchemaKeys((prev) => ({ ...prev, [p]: !prev[p] }))}
                          />
                        ))}
                      </div>
                    )}
                  </div>
                )
              })}
            </div>
          </Card>

          <Card className="p-4">
            <h2 className="text-sm font-medium text-vg-fg mb-2">Schema for Weaviate</h2>
            <p className="text-vg-muted text-xs mb-3">
              Class name and properties to write. Toggle keys to include.
            </p>
            <div className="space-y-3">
              <label className="block text-sm text-vg-muted">
                Class name
                <input
                  type="text"
                  value={className}
                  onChange={(e) => setClassName(e.target.value)}
                  placeholder="e.g. Document"
                  className="mt-1 min-h-9 rounded-vg border border-vg-border bg-vg-surface px-3 py-2 text-vg-fg text-sm w-full"
                />
              </label>
              <div>
                <span className="text-sm text-vg-muted">
                  Properties
                  <span className="ml-2 text-vg-accent">
                    ({schemaKeyList.filter((k) => schemaKeys[k]).length} selected)
                  </span>
                </span>
                <div className="mt-1.5 flex flex-wrap gap-2 max-h-[200px] overflow-y-auto">
                  {schemaKeyList.map((k) => (
                    <label
                      key={k}
                      className={`flex items-center gap-2 px-2 py-1.5 rounded-vg border text-sm cursor-pointer ${
                        schemaKeys[k] ? 'border-vg-accent/50 bg-vg-accent/10 text-vg-accent' : 'border-vg-border bg-vg-surface hover:border-vg-accent/50'
                      }`}
                    >
                      <input
                        type="checkbox"
                        checked={schemaKeys[k] ?? false}
                        onChange={(e) => setSchemaKeys((prev) => ({ ...prev, [k]: e.target.checked }))}
                        className="rounded border-vg-border"
                      />
                      <span className="text-vg-fg">{k}</span>
                    </label>
                  ))}
                </div>
              </div>
              <Button type="button" onClick={handleWrite} disabled={writing} className="gap-2 w-full sm:w-auto">
                <FileJson className="size-4" aria-hidden />
                {writing ? 'Writing…' : 'Write to Weaviate'}
              </Button>
              {writeResult && (
                <div
                  className={`mt-3 p-3 rounded-vg border text-sm ${
                    writeResult.success
                      ? 'bg-green-500/10 border-green-500/40 text-green-600 dark:text-green-400'
                      : 'bg-red-500/10 border-red-500/40 text-red-600 dark:text-red-400'
                  }`}
                  role="alert"
                >
                  {writeResult.message}
                </div>
              )}
            </div>
          </Card>
        </div>
      )}
    </div>
  )
}
