import type { QualityJob, QualityJobRun, QualityResult, QualitySettings } from '@/types'
import { get, post, put, del } from './index'

// ── Settings ──────────────────────────────────────────────────────────────────
export const fetchQualitySettings = () =>
  get<QualitySettings>('/api/quality/settings')

export const updateQualitySettings = (body: Partial<QualitySettings>) =>
  put<{ status: string }>('/api/quality/settings', body)

// ── Jobs ──────────────────────────────────────────────────────────────────────
export const fetchQualityJobs = () =>
  get<QualityJob[]>('/api/quality/jobs')

export const fetchQualityJob = (id: string) =>
  get<QualityJob>(`/api/quality/jobs/${id}`)

export const createQualityJob = (body: Partial<QualityJob>) =>
  post<QualityJob>('/api/quality/jobs', body)

export const updateQualityJob = (id: string, body: Partial<QualityJob>) =>
  put<QualityJob>(`/api/quality/jobs/${id}`, body)

export const deleteQualityJob = (id: string) =>
  del<void>(`/api/quality/jobs/${id}`)

// ── Triggers ──────────────────────────────────────────────────────────────────
export const triggerQualityJob = (id: string) =>
  post<{ run_id: string }>(`/api/quality/jobs/${id}/run`, {})

export const testQualityJob = (id: string) =>
  post<{ run_id: string }>(`/api/quality/jobs/${id}/test`, {})

// ── Runs ──────────────────────────────────────────────────────────────────────
export const fetchQualityJobRuns = (jobId: string, limit = 20) =>
  get<QualityJobRun[]>(`/api/quality/jobs/${jobId}/runs?limit=${limit}`)

export const fetchQualityJobRun = (runId: string) =>
  get<QualityJobRun>(`/api/quality/runs/${runId}`)

export const fetchQualityResults = (runId: string) =>
  get<QualityResult[]>(`/api/quality/runs/${runId}/results`)

export const fetchQualityResultsByConv = (convId: string) =>
  get<QualityResult[]>(`/api/quality/conversations/${convId}/results`)
