// ── Fanpage ───────────────────────────────────────────────────────────────────
export type Channel = 'messenger' | 'zalo'

export interface Fanpage {
  id: string
  name: string
  channel: Channel
  pageId: string
  accessToken?: string
  botEnabled: boolean
  handoffMinutes: number
  zaloNotifyPhone: string
  createdAt: string
  updatedAt: string
}

// ── Customer ──────────────────────────────────────────────────────────────────
export type FunnelStage = 'cold' | 'warm' | 'hot' | 'customer'

export interface Customer {
  id: string
  psid: string
  zaloId: string
  fanpageId: string
  name: string
  phone: string
  avatarUrl: string
  funnelStage: FunnelStage
  leadScore: number
  notes: string
  lastSeenAt: string
  createdAt: string
}

// ── Conversation ──────────────────────────────────────────────────────────────
export type ConvStatus = 'active' | 'admin' | 'closed'

export interface Conversation {
  id: string
  customerId: string
  customerName?: string
  fanpageId: string
  channel: Channel
  status: ConvStatus
  adminActive: boolean
  startedAt: string
  updatedAt: string
}

// ── Message ───────────────────────────────────────────────────────────────────
export type MessageRole = 'user' | 'bot' | 'admin'
export type MessageType = 'text' | 'audio' | 'image'

export interface Message {
  id: string
  conversationId: string
  role: MessageRole
  type: MessageType
  content: string
  mediaUrl?: string
  sentAt: string
}

// ── Lead ──────────────────────────────────────────────────────────────────────
export type LeadStatus = 'pending' | 'contacted' | 'converted' | 'lost'

export interface Lead {
  id: string
  customerId: string
  customerName: string
  phone: string
  fanpageId: string
  fanpageName: string
  funnelStage: FunnelStage
  status: LeadStatus
  note: string
  conversationId: string
  detectedAt: string
  updatedAt: string
}

// ── Stats ─────────────────────────────────────────────────────────────────────
export interface StatsSummary {
  totalLeadsToday: number
  activeConversations: number
  avgResponseTimeSec: number
  responseRate24h: number
  totalCustomers: number
  adminHandoffCountToday: number
}

export interface ConversionPoint {
  date: string
  leads: number
  contacted: number
  converted: number
  rate: number
}

// ── Quality ───────────────────────────────────────────────────────────────────
export type QualityJobType     = 'qc_analysis' | 'classification' | 'bot_performance'
export type QualityScheduleType = 'manual' | 'cron'
export type QualityRunStatus   = 'running' | 'success' | 'error' | 'cancelled'
export type QualityVerdict     = 'PASS' | 'FAIL' | 'SKIP' | 'NGHIEM_TRONG' | 'CAN_CAI_THIEN'

export interface QualityJob {
  id: string
  fanpageId: string
  name: string
  jobType: QualityJobType
  rulesContent: string
  rulesConfig: string
  skipConditions: string
  aiProvider: string
  aiModel: string
  scheduleType: QualityScheduleType
  scheduleCron: string
  outputConfig: string
  active: boolean
  lastRunAt: string | null
  lastRunStatus: string
  createdAt: string
  updatedAt: string
}

export interface QualityJobRun {
  id: string
  jobId: string
  status: QualityRunStatus
  triggeredBy: string
  startedAt: string
  finishedAt: string | null
  summary: string   // JSON string
  errorMessage: string
  createdAt: string
}

export interface QualityRunSummary {
  conversations_found: number
  conversations_analyzed: number
  conversations_passed: number
  conversations_errors: number
  issues_found: number
}

export interface QualityResult {
  id: string
  jobRunId: string
  conversationId: string
  resultType: 'conversation_evaluation' | 'qc_violation' | 'classification_tag' | 'bot_score'
  verdict: QualityVerdict
  score: number
  ruleName: string
  evidence: string
  explanation: string
  suggestion: string
  detail: string   // JSON string
  aiRawResponse: string
  createdAt: string
}

export interface QualitySettings {
  ai_provider: string
  ai_model: string
  ai_api_key: string
  ai_batch_mode: string
  ai_batch_size: string
  ai_max_tokens: string
  [key: string]: string
}

// ── Media Library ─────────────────────────────────────────────────────────────
export type MediaCategory = 'product' | 'feedback' | 'certificate' | 'price_card'

export interface MediaItem {
  id: string
  fanpageId: string
  name: string
  category: MediaCategory
  url: string
  mimeType: string
  tags: string[]
  createdAt: string
}
