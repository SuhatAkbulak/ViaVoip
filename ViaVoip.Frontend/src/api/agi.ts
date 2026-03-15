import { apiFetch } from './client'

export type AgiStatusResponse = {
  ok: boolean
  port: number
  message: string
  agiUrl?: string | null
}

export async function getAgiStatus(): Promise<AgiStatusResponse> {
  return apiFetch<AgiStatusResponse>('/agi/status')
}

export type AgiConnectionInfo = {
  connectedAt: string
  channel: string
  callerId: string | null
  scriptName: string
  uniqueId: string | null
}

export async function getRecentAgiConnections(params?: {
  lastSeconds?: number
  limit?: number
}): Promise<AgiConnectionInfo[]> {
  const sp = new URLSearchParams()
  if (params?.lastSeconds != null) sp.set('lastSeconds', String(params.lastSeconds))
  if (params?.limit != null) sp.set('limit', String(params.limit))
  const q = sp.toString()
  return apiFetch<AgiConnectionInfo[]>(`/agi/recent${q ? `?${q}` : ''}`)
}
