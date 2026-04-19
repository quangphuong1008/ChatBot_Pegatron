const TOKEN_KEY = 'social_token'
const USER_KEY  = 'social_user'

export interface AuthUser {
  id: string
  email: string
  name: string
}

export function getToken(): string | null {
  return localStorage.getItem(TOKEN_KEY)
}

export function getUser(): AuthUser | null {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try { return JSON.parse(raw) } catch { return null }
}

export function setAuth(token: string, user: AuthUser): void {
  localStorage.setItem(TOKEN_KEY, token)
  localStorage.setItem(USER_KEY, JSON.stringify(user))
}

export function clearAuth(): void {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

export function isAuthenticated(): boolean {
  const token = getToken()
  if (!token) return false
  try {
    // Decode payload (no verify; backend verifies)
    const payload = JSON.parse(atob(token.split('.')[1]))
    return payload.exp * 1000 > Date.now()
  } catch {
    return false
  }
}

function getCoreURL(): string {
  const configured = (import.meta.env.VITE_CORE_URL ?? '').trim()
  return configured
}

export function redirectToCore(): boolean {
  try {
    const coreURL = getCoreURL()
    if (!coreURL) return false

    const target = new URL(coreURL, window.location.origin)
    // Avoid redirect loops when CORE_URL points to this frontend.
    if (target.origin === window.location.origin) return false
    window.location.href = target.toString()
    return true
  } catch {
    return false
  }
}
