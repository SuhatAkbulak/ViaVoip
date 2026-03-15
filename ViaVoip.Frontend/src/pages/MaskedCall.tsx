import { useState, useEffect } from 'react'
import { PhoneCall } from 'lucide-react'
import { Button, Card, CardContent, CardHeader, Input, Alert } from '../components/ui'
import { validateMaskedCall, startMaskedCall } from '../api/calls'
import { getVirtualPBXList, type VirtualPBXItem } from '../api/virtualpbx'

export default function MaskedCall() {
  const [pbxList, setPbxList] = useState<VirtualPBXItem[]>([])
  const [pbxId, setPbxId] = useState<number>(0)
  const [firstNumber, setFirstNumber] = useState('')
  const [secondNumber, setSecondNumber] = useState('')
  const [timeoutMs, setTimeoutMs] = useState(30000)
  const [loadingPbx, setLoadingPbx] = useState(true)
  const [loadingValidate, setLoadingValidate] = useState(false)
  const [loadingStart, setLoadingStart] = useState(false)
  const [result, setResult] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setLoadingPbx(true)
    getVirtualPBXList()
      .then((list) => {
        if (!cancelled) {
          setPbxList(list)
          if (list.length > 0 && pbxId === 0) setPbxId(list[0].id)
        }
      })
      .catch(() => {
        if (!cancelled) setPbxList([])
      })
      .finally(() => {
        if (!cancelled) setLoadingPbx(false)
      })
    return () => { cancelled = true }
  }, [])

  useEffect(() => {
    if (pbxList.length > 0 && !pbxList.some((p) => p.id === pbxId)) {
      setPbxId(pbxList[0].id)
    }
  }, [pbxList, pbxId])

  async function handleValidate() {
    if (!pbxId) return
    setLoadingValidate(true)
    setError(null)
    setResult(null)
    try {
      const res = await validateMaskedCall({
        pbxId,
        firstNumber,
        secondNumber,
        timeoutMs,
      })
      setResult(`${res.message} (pbxHost=${res.pbxHost})`)
    } catch (e: any) {
      setError(e.message || 'Validation failed.')
    } finally {
      setLoadingValidate(false)
    }
  }

  async function handleStart() {
    if (!pbxId) return
    setLoadingStart(true)
    setError(null)
    setResult(null)
    try {
      await startMaskedCall({
        pbxId,
        firstNumber,
        secondNumber,
        timeoutMs,
      })
      setResult('Call request sent.')
    } catch (e: any) {
      setError(e.message || 'Failed to start call.')
    } finally {
      setLoadingStart(false)
    }
  }

  return (
    <div>
      <h1 className="text-xl font-semibold text-vg-fg mb-2 flex items-center gap-2">
        <PhoneCall className="size-5 text-vg-accent" aria-hidden />
        Masked Call
      </h1>
      <p className="text-vg-muted text-sm mb-6">
        Dial two numbers (firstNumber / secondNumber) via the selected PBX with masking.
      </p>
      <Card>
        <CardHeader className="border-b border-vg-border px-4 py-3 text-sm font-medium text-vg-muted">
          Call parameters
        </CardHeader>
        <CardContent className="p-4 space-y-3">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-xs text-vg-muted mb-1">PBX</label>
              <select
                value={pbxId}
                onChange={e => setPbxId(Number(e.target.value))}
                disabled={loadingPbx || pbxList.length === 0}
                className="w-full rounded-vg border border-vg-border bg-vg-bg text-vg-fg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-vg-accent focus:border-transparent disabled:opacity-50"
              >
                {loadingPbx && (
                  <option value={0}>Loading...</option>
                )}
                {!loadingPbx && pbxList.length === 0 && (
                  <option value={0}>No PBX — Add one in Project Settings first</option>
                )}
                {!loadingPbx && pbxList.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.host || p.trunkName || `PBX #${p.id}`} (Id: {p.id})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs text-vg-muted mb-1">firstNumber</label>
              <Input
                value={firstNumber}
                onChange={e => setFirstNumber(e.target.value)}
                placeholder="507..."
              />
            </div>
            <div>
              <label className="block text-xs text-vg-muted mb-1">secondNumber</label>
              <Input
                value={secondNumber}
                onChange={e => setSecondNumber(e.target.value)}
                placeholder="541..."
              />
            </div>
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-xs text-vg-muted mb-1">timeoutMs</label>
              <Input
                type="number"
                value={timeoutMs}
                onChange={e => setTimeoutMs(Number(e.target.value))}
                min={0}
              />
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2 pt-2">
            <Button
              type="button"
              variant="secondary"
              disabled={loadingValidate || !pbxId || pbxList.length === 0}
              onClick={handleValidate}
            >
              {loadingValidate ? 'Validating...' : 'Validate only (no call)'}
            </Button>
            <Button
              type="button"
              disabled={loadingStart || !pbxId || pbxList.length === 0}
              onClick={handleStart}
              className="bg-vg-accent hover:bg-vg-accent/90"
            >
              {loadingStart ? 'Dialing...' : 'Start call (dial)'}
            </Button>
          </div>
          <p className="text-xs text-vg-muted mt-1">
            &quot;Start call&quot; actually dials both numbers. Validate only checks parameters.
          </p>
          {error && (
            <div className="mt-3">
              <Alert variant="danger">{error}</Alert>
            </div>
          )}
          {result && !error && (
            <div className="mt-3">
              <Alert>{result}</Alert>
            </div>
          )}
        </CardContent>
      </Card>

      <div className="mt-6 rounded-vg border border-vg-border bg-vg-bg2/50 px-4 py-3">
        <p className="text-xs text-vg-muted font-medium mb-2">Dialplan example [ViaGuardMasked] — KVKK (first party only)</p>
        <p className="text-xs text-vg-muted mb-2">KVKK MP3 is played only to the first party; then the second number is dialed. Set KVKK_FILE to your MikoPBX custom media path.</p>
        <pre className="text-xs text-vg-fg font-mono whitespace-pre overflow-x-auto">
{`[ViaGuardMasked]
exten => _X.,1,AGI(\${AGI_URL})
exten => _X.,2,Set(TARGET=\${IF(\$[\${LEN(\${VIAGUARD_DIAL_TARGET})} > 0]?\${VIAGUARD_DIAL_TARGET}:\${EXTEN})})
exten => _X.,3,Set(KVKK_FILE=/storage/usbdisk1/mikopbx/media/custom/ttsmakerfile2026314214646)
exten => _X.,4,Playback(\${KVKK_FILE},none)
exten => _X.,5,Dial(PJSIP/\${TARGET}@\${VIAGUARD_TRUNK},60)
exten => _X.,6,Hangup()`}
        </pre>
      </div>
    </div>
  )
}

