package models

import "time"

// ── Fanpage ──────────────────────────────────────────────────────────────────

type Channel = string

const (
	ChannelMessenger Channel = "messenger"
	ChannelZalo      Channel = "zalo"
)

type Fanpage struct {
	ID              string    `json:"id"`
	Name            string    `json:"name"`
	Channel         Channel   `json:"channel"`
	PageID          string    `json:"pageId"`
	AccessToken     string    `json:"accessToken,omitempty"`
	BotEnabled      bool      `json:"botEnabled"`
	HandoffMinutes  int       `json:"handoffMinutes"` // default 30
	ZaloNotifyPhone string    `json:"zaloNotifyPhone"`
	CreatedAt       time.Time `json:"createdAt"`
	UpdatedAt       time.Time `json:"updatedAt"`
}

// ── Customer (CRM) ───────────────────────────────────────────────────────────

type FunnelStage = string

const (
	StageCold     FunnelStage = "cold"
	StageWarm     FunnelStage = "warm"
	StageHot      FunnelStage = "hot"
	StageCustomer FunnelStage = "customer"
)

type Customer struct {
	ID          string      `json:"id"`
	PSID        string      `json:"psid"`     // Facebook Page-Scoped User ID
	ZaloID      string      `json:"zaloId"`
	FanpageID   string      `json:"fanpageId"`
	Name        string      `json:"name"`
	Phone       string      `json:"phone"`
	AvatarURL   string      `json:"avatarUrl"`
	FunnelStage FunnelStage `json:"funnelStage"`
	LeadScore   int         `json:"leadScore"`
	Notes       string      `json:"notes"`
	LastSeenAt  time.Time   `json:"lastSeenAt"`
	CreatedAt   time.Time   `json:"createdAt"`
}

// ── Conversation ─────────────────────────────────────────────────────────────

type ConvStatus = string

const (
	ConvStatusActive ConvStatus = "active"   // bot đang xử lý
	ConvStatusAdmin  ConvStatus = "admin"    // admin đang tiếp quản
	ConvStatusClosed ConvStatus = "closed"   // đã kết thúc
)

type Conversation struct {
	ID           string     `json:"id"`
	CustomerID   string     `json:"customerId"`
	CustomerName string     `json:"customerName,omitempty"`
	FanpageID    string     `json:"fanpageId"`
	Channel      Channel    `json:"channel"`
	Status       ConvStatus `json:"status"`
	AdminActive  bool       `json:"adminActive"`
	StartedAt    time.Time  `json:"startedAt"`
	UpdatedAt    time.Time  `json:"updatedAt"`
}

// ── Message ──────────────────────────────────────────────────────────────────

type MessageRole = string
type MessageType = string

const (
	RoleUser  MessageRole = "user"
	RoleBot   MessageRole = "bot"
	RoleAdmin MessageRole = "admin"

	TypeText  MessageType = "text"
	TypeAudio MessageType = "audio"
	TypeImage MessageType = "image"
)

type Message struct {
	ID             string      `json:"id"`
	ConversationID string      `json:"conversationId"`
	Role           MessageRole `json:"role"`
	Type           MessageType `json:"type"`
	Content        string      `json:"content"`
	MediaURL       string      `json:"mediaUrl,omitempty"`
	SentAt         time.Time   `json:"sentAt"`
}

// ── Lead ─────────────────────────────────────────────────────────────────────

type LeadStatus = string

const (
	LeadPending   LeadStatus = "pending"    // chờ telesale
	LeadContacted LeadStatus = "contacted"  // đã gọi
	LeadConverted LeadStatus = "converted"  // chốt được
	LeadLost      LeadStatus = "lost"       // không chốt được
)

type Lead struct {
	ID             string     `json:"id"`
	CustomerID     string     `json:"customerId"`
	CustomerName   string     `json:"customerName"`
	Phone          string     `json:"phone"`
	FanpageID      string     `json:"fanpageId"`
	FanpageName    string     `json:"fanpageName"`
	FunnelStage    FunnelStage `json:"funnelStage"`
	Status         LeadStatus `json:"status"`
	Note           string     `json:"note"`
	ConversationID string     `json:"conversationId"`
	DetectedAt     time.Time  `json:"detectedAt"`
	UpdatedAt      time.Time  `json:"updatedAt"`
}

// ── Media Library ────────────────────────────────────────────────────────────

type MediaCategory = string

const (
	MediaProduct    MediaCategory = "product"
	MediaFeedback   MediaCategory = "feedback"
	MediaCertificate MediaCategory = "certificate"
	MediaPriceCard  MediaCategory = "price_card"
)

type MediaItem struct {
	ID        string        `json:"id"`
	FanpageID string        `json:"fanpageId"`
	Name      string        `json:"name"`
	Category  MediaCategory `json:"category"`
	URL       string        `json:"url"`
	MimeType  string        `json:"mimeType"`
	Tags      []string      `json:"tags"`
	CreatedAt time.Time     `json:"createdAt"`
}

// ── Stats ────────────────────────────────────────────────────────────────────

type StatsSummary struct {
	TotalLeadsToday       int     `json:"totalLeadsToday"`
	ActiveConversations   int     `json:"activeConversations"`
	AvgResponseTimeSec    float64 `json:"avgResponseTimeSec"`
	ResponseRate24h       float64 `json:"responseRate24h"`
	TotalCustomers        int     `json:"totalCustomers"`
	AdminHandoffCount     int     `json:"adminHandoffCountToday"`
}

type ConversionPoint struct {
	Date       string  `json:"date"`
	Leads      int     `json:"leads"`
	Contacted  int     `json:"contacted"`
	Converted  int     `json:"converted"`
	Rate       float64 `json:"rate"`
}

// ── Quality Evaluation ───────────────────────────────────────────────────────

type QualityJobType = string

const (
	QualityJobQC             QualityJobType = "qc_analysis"
	QualityJobClassification QualityJobType = "classification"
	QualityJobBotPerformance QualityJobType = "bot_performance"
)

type QualityScheduleType = string

const (
	QualityScheduleManual QualityScheduleType = "manual"
	QualityScheduleCron   QualityScheduleType = "cron"
)

type QualityJob struct {
	ID             string     `json:"id"`
	FanpageID      string     `json:"fanpageId"`      // "" = all fanpages
	Name           string     `json:"name"`
	JobType        string     `json:"jobType"`        // qc_analysis | classification | bot_performance
	RulesContent   string     `json:"rulesContent"`   // markdown for qc_analysis
	RulesConfig    string     `json:"rulesConfig"`    // JSON for classification
	SkipConditions string     `json:"skipConditions"`
	AIProvider     string     `json:"aiProvider"`     // claude | gemini
	AIModel        string     `json:"aiModel"`
	ScheduleType   string     `json:"scheduleType"`
	ScheduleCron   string     `json:"scheduleCron"`
	OutputConfig   string     `json:"outputConfig"`   // JSON [{type:telegram,...}]
	Active         bool       `json:"active"`
	LastRunAt      *time.Time `json:"lastRunAt"`
	LastRunStatus  string     `json:"lastRunStatus"`
	CreatedAt      time.Time  `json:"createdAt"`
	UpdatedAt      time.Time  `json:"updatedAt"`
}

type QualityJobRun struct {
	ID           string     `json:"id"`
	JobID        string     `json:"jobId"`
	Status       string     `json:"status"`       // running | success | error | cancelled
	TriggeredBy  string     `json:"triggeredBy"`  // scheduler | manual
	StartedAt    time.Time  `json:"startedAt"`
	FinishedAt   *time.Time `json:"finishedAt"`
	Summary      string     `json:"summary"`      // JSON progress metrics
	ErrorMessage string     `json:"errorMessage"`
	CreatedAt    time.Time  `json:"createdAt"`
}

// QualityRunSummary is decoded from QualityJobRun.Summary
type QualityRunSummary struct {
	ConversationsFound    int `json:"conversations_found"`
	ConversationsAnalyzed int `json:"conversations_analyzed"`
	ConversationsPassed   int `json:"conversations_passed"`
	ConversationsErrors   int `json:"conversations_errors"`
	IssuesFound           int `json:"issues_found"`
}

type QualityResult struct {
	ID             string    `json:"id"`
	JobRunID       string    `json:"jobRunId"`
	ConversationID string    `json:"conversationId"`
	ResultType     string    `json:"resultType"`  // conversation_evaluation | qc_violation | classification_tag | bot_score
	Verdict        string    `json:"verdict"`     // PASS | FAIL | SKIP | NGHIEM_TRONG | CAN_CAI_THIEN
	Score          int       `json:"score"`
	RuleName       string    `json:"ruleName"`
	Evidence       string    `json:"evidence"`
	Explanation    string    `json:"explanation"`
	Suggestion     string    `json:"suggestion"`
	Detail         string    `json:"detail"`          // JSON (review, summary, confidence, etc.)
	AIRawResponse  string    `json:"aiRawResponse"`
	CreatedAt      time.Time `json:"createdAt"`
}

type QualitySetting struct {
	Key       string    `json:"key"`
	Value     string    `json:"value"`
	UpdatedAt time.Time `json:"updatedAt"`
}
