import type { MediaItem } from '@/types'
import { get, post, put, del } from './index'

export interface MediaQuery {
  fanpageId?: string
  category?: string
}

export const fetchMedia      = (q: MediaQuery = {}) => {
  const qs = new URLSearchParams(q as Record<string, string>).toString()
  return get<MediaItem[]>(`/api/media${qs ? '?' + qs : ''}`)
}
export const fetchMediaItem  = (id: string)                    => get<MediaItem>(`/api/media/${id}`)
export const createMedia     = (data: Partial<MediaItem>)      => post<MediaItem>('/api/media', data)
export const updateMedia     = (id: string, data: Partial<MediaItem>) => put<{ id: string }>(`/api/media/${id}`, data)
export const deleteMedia     = (id: string)                    => del<void>(`/api/media/${id}`)
