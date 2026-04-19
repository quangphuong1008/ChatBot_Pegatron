import type { Fanpage } from '@/types'
import { get, post, put, del } from './index'

export const fetchFanpages   = () => get<Fanpage[]>('/api/fanpages')
export const fetchFanpage    = (id: string) => get<Fanpage>(`/api/fanpages/${id}`)
export const createFanpage   = (data: Partial<Fanpage>) => post<Fanpage>('/api/fanpages', data)
export const updateFanpage   = (id: string, data: Partial<Fanpage>) => put<Fanpage>(`/api/fanpages/${id}`, data)
export const deleteFanpage   = (id: string) => del<void>(`/api/fanpages/${id}`)
