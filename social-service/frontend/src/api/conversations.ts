import type { Conversation, Message } from '@/types'
import { get, post } from './index'

export const fetchConversations = (params?: { fanpageId?: string; status?: string }) => {
  const qs = new URLSearchParams(params as Record<string, string>).toString()
  return get<Conversation[]>(`/api/conversations${qs ? '?' + qs : ''}`)
}

export const fetchConversation = (id: string) => get<Conversation>(`/api/conversations/${id}`)

export const fetchMessages = (convId: string, params?: { limit?: number; offset?: number }) => {
  const qs = new URLSearchParams(params as Record<string, string>).toString()
  return get<Message[]>(`/api/conversations/${convId}/messages${qs ? '?' + qs : ''}`)
}

export const handoffConversation = (convId: string, action: 'takeover' | 'release') =>
  post<{ status: string }>(`/api/conversations/${convId}/handoff`, { action })

export const closeConversation = (convId: string) =>
  post<{ status: string }>(`/api/conversations/${convId}/close`, {})
