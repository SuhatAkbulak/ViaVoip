import { apiFetch } from './client'

export type MaskedCallValidateResult = {
  ok: boolean
  message: string
  pbxId: number
  firstNumber: string
  secondNumber: string
  timeoutMs: number
  pbxHost: string
}

export async function validateMaskedCall(body: {
  pbxId: number
  firstNumber: string
  secondNumber: string
  timeoutMs?: number
  app?: string | null
}): Promise<MaskedCallValidateResult> {
  return apiFetch<MaskedCallValidateResult>('/calls/masked/validate', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

export async function startMaskedCall(body: {
  pbxId: number
  firstNumber: string
  secondNumber: string
  timeoutMs?: number
  app?: string | null
}): Promise<void> {
  await apiFetch<void>('/calls/masked', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

// --- PlannedCall (Direct Planner) ---
export type PlannedCallItem = {
  id: number
  sipTrunk: string | null
  sipId: number | null
  callerNumber: string | null
  targetNumber: string | null
  createdAt: string | null
  expireAt: string | null
  isUsed: boolean
}

export async function createPlannedCall(body: {
  callerNumber: string
  targetNumber: string
  sipTrunk?: string | null
  sipId?: number | null
}): Promise<PlannedCallItem> {
  return apiFetch<PlannedCallItem>('/calls/PlannedCall', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

export async function getPlannedCalls(): Promise<PlannedCallItem[]> {
  return apiFetch<PlannedCallItem[]>('/calls/PlannedCall')
}

export async function getPlannedCallsUnused(): Promise<PlannedCallItem[]> {
  return apiFetch<PlannedCallItem[]>('/calls/PlannedCall/unused')
}

export async function markPlannedCallUsed(id: number): Promise<void> {
  await apiFetch<void>(`/calls/PlannedCall/${id}/used`, { method: 'PATCH' })
}

export async function deletePlannedCall(id: number): Promise<void> {
  await apiFetch<void>(`/calls/PlannedCall/${id}`, { method: 'DELETE' })
}

export type DeleteCountResponse = { deletedCount: number }

export async function deletePlannedCallExpired(): Promise<DeleteCountResponse> {
  return apiFetch<DeleteCountResponse>('/calls/PlannedCall/expired', { method: 'DELETE' })
}

export async function deletePlannedCallAll(): Promise<DeleteCountResponse> {
  return apiFetch<DeleteCountResponse>('/calls/PlannedCall/all', { method: 'DELETE' })
}

