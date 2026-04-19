import type { StatsSummary, ConversionPoint } from '@/types'
import { get } from './index'

export const fetchStatsSummary  = () => get<StatsSummary>('/api/stats/summary')
export const fetchConversionStats = () => get<ConversionPoint[]>('/api/stats/conversion')
