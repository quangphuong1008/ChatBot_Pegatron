import type { Lead } from '@/types'
import { get, patch } from './index'

export const fetchLeads = (params?: { status?: string; fanpageId?: string; limit?: number; offset?: number }) => {
  const p: Record<string, string> = {}
  if (params?.status)   p.status    = params.status
  if (params?.fanpageId) p.fanpageId = params.fanpageId
  if (params?.limit  != null) p.limit  = String(params.limit)
  if (params?.offset != null) p.offset = String(params.offset)
  const qs = new URLSearchParams(p).toString()
  return get<Lead[]>(`/api/leads${qs ? '?' + qs : ''}`)
}

export const updateLead = (id: string, status: string, note?: string) =>
  patch<{ id: string; status: string }>(`/api/leads/${id}`, { status, note: note ?? '' })
