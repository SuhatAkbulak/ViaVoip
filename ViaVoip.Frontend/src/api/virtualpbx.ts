import { apiFetch } from './client'

export type VirtualPBXItem = {
  id: number
  host?: string | null
  username?: string | null
  externalNumber?: string | null
  isActive: number
  connectionType?: string | null
  trunkName?: string | null
}

export async function getVirtualPBXList(): Promise<VirtualPBXItem[]> {
  return apiFetch<VirtualPBXItem[]>('/virtualpbx')
}
