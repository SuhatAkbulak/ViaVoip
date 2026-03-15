const API_BASE = import.meta.env.VITE_API_URL?.replace(/\/$/, '') || 'http://localhost:8812'

function getToken(): string | null {
  return localStorage.getItem('viavoip_token')
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  const token = getToken()
  const headers: HeadersInit = {
    'Content-Type': 'application/json',
    ...(options.headers as object),
  }
  if (token) (headers as Record<string, string>)['Authorization'] = `Bearer ${token}`

  const res = await fetch(`${API_BASE}/api${path}`, { ...options, headers })
  if (!res.ok) {
    const raw = await res.text()
    let message = res.statusText
    try {
      const err = JSON.parse(raw) as { message?: string; detail?: string; title?: string }
      message = err.message ?? err.detail ?? err.title ?? message
    } catch {
      if (raw && raw.length < 500) message = raw
    }
    throw new Error(message)
  }
  return res.json() as Promise<T>
}

export type LoginResponse = { token: string; username: string }
export async function login(username: string, password: string): Promise<LoginResponse> {
  return apiFetch<LoginResponse>('/auth/login', {
    method: 'POST',
    body: JSON.stringify({ username, password }),
  })
}

export type WeaviateDbItem = { id: number; name: string | null; host: string | null; port: number | null; apiKey: string | null; status: number | null }
export async function listWeaviateDbs(): Promise<WeaviateDbItem[]> {
  return apiFetch<WeaviateDbItem[]>('/weaviatedbs')
}
export async function getWeaviateDb(id: number): Promise<WeaviateDbItem> {
  return apiFetch<WeaviateDbItem>(`/weaviatedbs/${id}`)
}
export async function createWeaviateDb(payload: { name?: string; host: string; port?: number; apiKey?: string; status?: number }): Promise<WeaviateDbItem> {
  return apiFetch<WeaviateDbItem>('/weaviatedbs', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export type WeaviateTestResult = { success: boolean; message: string }
export async function testWeaviateConnection(payload: { host: string; port?: number; apiKey?: string }): Promise<WeaviateTestResult> {
  return apiFetch<WeaviateTestResult>('/projectsettings/weaviate/test', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export type WeaviateWriteResult = { writtenCount: number }
export async function writeWeaviateObjects(
  weaviateDbId: number,
  payload: { className: string; objects: Record<string, unknown>[] }
): Promise<WeaviateWriteResult> {
  return apiFetch<WeaviateWriteResult>(`/weaviatedbs/${weaviateDbId}/objects`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}
