import type { Customer } from '@/types'
import { get, patch } from './index'

export interface CustomerQuery {
  fanpageId?: string
  stage?: string
  search?: string
  limit?: number
  offset?: number
}

export const fetchCustomers = (q: CustomerQuery = {}) => {
  const params = new URLSearchParams()
  if (q.fanpageId) params.set('fanpageId', q.fanpageId)
  if (q.stage)     params.set('stage', q.stage)
  if (q.search)    params.set('search', q.search)
  if (q.limit)     params.set('limit', String(q.limit))
  if (q.offset)    params.set('offset', String(q.offset))
  const qs = params.toString()
  return get<Customer[]>(`/api/customers${qs ? '?' + qs : ''}`)
}

export const fetchCustomer  = (id: string) => get<Customer>(`/api/customers/${id}`)
export const updateCustomer = (id: string, data: Partial<Customer>) => patch<{ id: string }>(`/api/customers/${id}`, data)
