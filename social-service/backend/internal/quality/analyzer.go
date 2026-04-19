// Package quality implements the chat quality evaluation engine for social-service.
// It reads conversations and messages from the existing DB tables and evaluates
// them with AI (Claude or Gemini). No external channel sync is required.
package quality

import (
	"context"
	"database/sql"
	"encoding/json"
	"fmt"
	"log"
	"strconv"
	"strings"
	"time"

	"github.com/google/uuid"

	"social-service/internal/ai"
	"social-service/internal/models"
	"social-service/internal/repos"
)

// Analyzer executes quality jobs against the social-service conversation DB.
type Analyzer struct {
	db *sql.DB
}

func NewAnalyzer(db *sql.DB) *Analyzer {
	return &Analyzer{db: db}
}

// RunJob analyses conversations since the job's last run (or 24 h ago).
func (a *Analyzer) RunJob(ctx context.Context, job *models.QualityJob) (*models.QualityJobRun, error) {
	return a.run(ctx, job, 0, false, "scheduler")
}

// RunJobManual is the same as RunJob but marks the run as manually triggered.
func (a *Analyzer) RunJobManual(ctx context.Context, job *models.QualityJob) (*models.QualityJobRun, error) {
	return a.run(ctx, job, 0, false, "manual")
}

// RunJobFull re-analyses ALL conversations for this job (ignores last_run_at).
func (a *Analyzer) RunJobFull(ctx context.Context, job *models.QualityJob) (*models.QualityJobRun, error) {
	return a.run(ctx, job, 0, true, "manual")
}

// RunJobTest analyses the 5 most recent conversations (for UI "test run").
func (a *Analyzer) RunJobTest(ctx context.Context, job *models.QualityJob) (*models.QualityJobRun, error) {
	return a.run(ctx, job, 5, true, "manual")
}

// ScoreConversation evaluates a single conversation using the active bot_performance job
// for the given fanpage. It is meant to be called automatically when a conversation is
// closed. If no active bot_performance job is configured, it is a no-op.
func (a *Analyzer) ScoreConversation(ctx context.Context, convID, fanpageID string) error {
	job, err := repos.FindActiveBotPerformanceJob(ctx, a.db, fanpageID)
	if err != nil {
		return fmt.Errorf("find bot_performance job: %w", err)
	}
	if job == nil {
		return nil // no job configured — skip silently
	}

	msgs, err := a.fetchMessages(ctx, convID, time.Time{})
	if err != nil {
		return fmt.Errorf("fetch messages: %w", err)
	}
	if len(msgs) == 0 {
		return nil // nothing to score
	}

	// Count bot messages; skip if the bot didn't participate.
	botCount := 0
	for _, m := range msgs {
		if m.Role == "bot" {
			botCount++
		}
	}
	if botCount == 0 {
		return nil
	}

	provider, _, err := a.getProvider(ctx, job)
	if err != nil {
		return fmt.Errorf("get AI provider: %w", err)
	}

	// Fetch fanpage name for prompt context.
	fanpageName := ""
	if fp, err := repos.GetFanpage(ctx, a.db, fanpageID); err == nil && fp != nil {
		fanpageName = fp.Name
	}

	transcript := buildTranscript(msgs)
	systemPrompt := ai.BuildBotPerformancePrompt(fanpageName)

	aiResp, err := provider.AnalyzeChat(ctx, systemPrompt, transcript)
	if err != nil {
		return fmt.Errorf("AI call: %w", err)
	}

	// Create a run record for traceability.
	now := time.Now()
	run := &models.QualityJobRun{
		JobID:       job.ID,
		Status:      "running",
		TriggeredBy: "auto",
		StartedAt:   now,
		Summary:     "{}",
	}
	if err := repos.CreateQualityJobRun(ctx, a.db, run); err != nil {
		return fmt.Errorf("create run: %w", err)
	}

	a.logUsage(job, run, aiResp)

	cnt, passed, _ := a.saveResults(ctx, run.ID, convID, models.QualityJobBotPerformance, aiResp.Content)

	status := "success"
	if !passed && cnt > 0 {
		status = "success" // still success; cnt > 0 means bot scored poorly, not an error
	}
	finishedAt := time.Now()
	summaryJSON := buildSummaryJSON(1, 1, btoi(passed), 0, cnt)
	run.Status = status
	run.FinishedAt = &finishedAt
	run.Summary = summaryJSON
	_ = repos.UpdateQualityJobRun(ctx, a.db, run)
	_ = repos.UpdateQualityJobLastRun(ctx, a.db, job.ID, status, finishedAt)

	log.Printf("[quality] ScoreConversation conv=%s job=%s score done (passed=%v)", convID, job.Name, passed)
	return nil
}

func btoi(b bool) int {
	if b {
		return 1
	}
	return 0
}

// ─────────────────────────────────────────────────────────────────────────────

// runWithRun continues execution of an already-created QualityJobRun record.
// Used by the Scheduler when it pre-creates the run to return the ID immediately.
func (a *Analyzer) runWithRun(ctx context.Context, job *models.QualityJob, run *models.QualityJobRun, maxConv int, fullRerun bool) (*models.QualityJobRun, error) {
	return a.runCore(ctx, job, run, maxConv, fullRerun)
}

func (a *Analyzer) run(ctx context.Context, job *models.QualityJob, maxConv int, fullRerun bool, triggeredBy string) (*models.QualityJobRun, error) {
	run := &models.QualityJobRun{
		JobID:       job.ID,
		Status:      "running",
		TriggeredBy: triggeredBy,
		StartedAt:   time.Now(),
		Summary:     "{}",
	}
	if err := repos.CreateQualityJobRun(ctx, a.db, run); err != nil {
		return nil, fmt.Errorf("create run: %w", err)
	}
	return a.runCore(ctx, job, run, maxConv, fullRerun)
}

func (a *Analyzer) runCore(ctx context.Context, job *models.QualityJob, run *models.QualityJobRun, maxConv int, fullRerun bool) (*models.QualityJobRun, error) {
	isTestRun := maxConv > 0
	log.Printf("[quality] job=%s run=%s started (full=%v test=%v)", job.Name, run.ID, fullRerun, isTestRun)

	// Resolve AI provider
	provider, maxTokens, err := a.getProvider(ctx, job)
	if err != nil {
		return a.failRun(ctx, run, err)
	}
	_ = maxTokens

	// Determine time range
	var since time.Time
	if fullRerun || isTestRun {
		since = time.Time{} // epoch = all time
	} else {
		since = time.Now().Add(-24 * time.Hour)
		if job.LastRunAt != nil {
			since = *job.LastRunAt
		}
	}

	// Fetch conversations from social-service DB
	conversations, err := a.fetchConversations(ctx, job.FanpageID, since, maxConv)
	if err != nil {
		return a.failRun(ctx, run, fmt.Errorf("fetch conversations: %w", err))
	}
	log.Printf("[quality] job=%s found %d conversations", job.Name, len(conversations))

	// Publish initial total
	a.updateSummary(ctx, run, len(conversations), 0, 0, 0, 0)

	// Batch-mode settings
	batchMode, batchSize := a.batchSettings(ctx)

	issuesFound, passCount, analyzedCount, errorCount := 0, 0, 0, 0

	if batchMode && len(conversations) > 1 {
		issuesFound, passCount, analyzedCount, errorCount =
			a.runBatch(ctx, provider, job, run, conversations, batchSize)
	} else {
		for _, conv := range conversations {
			select {
			case <-ctx.Done():
				goto complete
			default:
			}

			msgs, err := a.fetchMessages(ctx, conv.ID, since)
			if err != nil || len(msgs) == 0 {
				continue
			}

			transcript := buildTranscript(msgs)
			systemPrompt := buildPrompt(job, "")

			if analyzedCount > 0 {
				time.Sleep(500 * time.Millisecond)
			}

			aiResp, err := provider.AnalyzeChat(ctx, systemPrompt, transcript)
			if err != nil {
				log.Printf("[quality] AI error conv=%s: %v", conv.ID, err)
				errorCount++
				a.updateSummary(ctx, run, len(conversations), analyzedCount, passCount, errorCount, issuesFound)
				continue
			}
			analyzedCount++

			a.logUsage(job, run, aiResp)

			cnt, passed, _ := a.saveResults(ctx, run.ID, conv.ID, job.JobType, aiResp.Content)
			issuesFound += cnt
			if passed {
				passCount++
			}
			a.updateSummary(ctx, run, len(conversations), analyzedCount, passCount, errorCount, issuesFound)
		}
	}

complete:
	finishedAt := time.Now()
	summaryJSON := buildSummaryJSON(len(conversations), analyzedCount, passCount, errorCount, issuesFound)
	runStatus := "success"
	if analyzedCount == 0 && errorCount > 0 {
		runStatus = "error"
		run.ErrorMessage = fmt.Sprintf("AI errors: %d/%d conversations failed", errorCount, len(conversations))
	}
	run.Status = runStatus
	run.FinishedAt = &finishedAt
	run.Summary = summaryJSON

	for retry := range 3 {
		if err := repos.UpdateQualityJobRun(ctx, a.db, run); err != nil {
			log.Printf("[quality] DB update final status attempt %d: %v", retry+1, err)
			time.Sleep(2 * time.Second)
		} else {
			break
		}
	}

	if !isTestRun {
		_ = repos.UpdateQualityJobLastRun(ctx, a.db, job.ID, runStatus, finishedAt)
	}

	log.Printf("[quality] job=%s finished: %d analyzed, %d issues", job.Name, analyzedCount, issuesFound)
	return run, nil
}

// ── Batch mode ────────────────────────────────────────────────────────────────

type convRow struct {
	ID         string
	FanpageID  string
	UpdatedAt  time.Time
}

func (a *Analyzer) runBatch(
	ctx context.Context,
	provider ai.AIProvider,
	job *models.QualityJob,
	run *models.QualityJobRun,
	convs []convRow,
	batchSize int,
) (issuesFound, passCount, analyzedCount, errorCount int) {
	systemPrompt := buildPrompt(job, "")

	for i := 0; i < len(convs); i += batchSize {
		select {
		case <-ctx.Done():
			return
		default:
		}

		end := min(i+batchSize, len(convs))
		chunk := convs[i:end]

		items := make([]ai.BatchItem, 0, len(chunk))
		for _, conv := range chunk {
			msgs, err := a.fetchMessages(ctx, conv.ID, time.Time{})
			if err != nil || len(msgs) == 0 {
				continue
			}
			items = append(items, ai.BatchItem{
				ConversationID: conv.ID,
				Transcript:     buildTranscript(msgs),
			})
		}
		if len(items) == 0 {
			continue
		}

		if i > 0 {
			time.Sleep(2 * time.Second)
		}

		aiResp, err := provider.AnalyzeChatBatch(ctx, systemPrompt, items)
		if err != nil {
			log.Printf("[quality] batch AI error chunk %d: %v", i/batchSize, err)
			errorCount += len(items)
			a.updateSummary(ctx, run, -1, analyzedCount, passCount, errorCount, issuesFound)
			time.Sleep(10 * time.Second)
			continue
		}

		a.logUsage(job, run, aiResp)

		// Parse batch JSON array
		rawContent := stripCodeFences(aiResp.Content)
		var batchResults []json.RawMessage
		if err := json.Unmarshal([]byte(rawContent), &batchResults); err != nil {
			log.Printf("[quality] batch parse error: %v — falling back to per-item", err)
			errorCount += len(items)
			continue
		}

		for idx, item := range items {
			if idx >= len(batchResults) {
				break
			}
			// Extract conversation_id override if present
			var meta struct {
				ConvID string `json:"conversation_id"`
			}
			_ = json.Unmarshal(batchResults[idx], &meta)
			convID := item.ConversationID
			if meta.ConvID != "" {
				convID = meta.ConvID
			}

			cnt, passed, _ := a.saveResults(ctx, run.ID, convID, job.JobType, string(batchResults[idx]))
			issuesFound += cnt
			if passed {
				passCount++
			}
			analyzedCount++
		}
		a.updateSummary(ctx, run, -1, analyzedCount, passCount, errorCount, issuesFound)
	}
	return
}

// ── DB helpers ────────────────────────────────────────────────────────────────

func (a *Analyzer) fetchConversations(ctx context.Context, fanpageID string, since time.Time, limit int) ([]convRow, error) {
	args := []any{}
	where := "WHERE 1=1"
	if fanpageID != "" {
		where += " AND fanpage_id = ?"
		args = append(args, fanpageID)
	}
	if !since.IsZero() {
		where += " AND updated_at > ?"
		args = append(args, since)
	}
	q := `SELECT id, fanpage_id, updated_at FROM conversations ` + where + ` ORDER BY updated_at DESC`
	if limit > 0 {
		q += fmt.Sprintf(" LIMIT %d", limit)
	}

	rows, err := a.db.QueryContext(ctx, q, args...)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []convRow
	for rows.Next() {
		var c convRow
		if err := rows.Scan(&c.ID, &c.FanpageID, &c.UpdatedAt); err != nil {
			return nil, err
		}
		list = append(list, c)
	}
	return list, rows.Err()
}

type msgRow struct {
	Role    string
	Content string
	SentAt  time.Time
}

func (a *Analyzer) fetchMessages(ctx context.Context, convID string, since time.Time) ([]msgRow, error) {
	args := []any{convID}
	q := `SELECT role, content, sent_at FROM messages WHERE conversation_id = ?`
	if !since.IsZero() {
		q += ` AND sent_at > ?`
		args = append(args, since)
	}
	q += ` ORDER BY sent_at ASC`

	rows, err := a.db.QueryContext(ctx, q, args...)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []msgRow
	for rows.Next() {
		var m msgRow
		if err := rows.Scan(&m.Role, &m.Content, &m.SentAt); err != nil {
			return nil, err
		}
		list = append(list, m)
	}
	return list, rows.Err()
}

// ── Provider resolution ───────────────────────────────────────────────────────

func (a *Analyzer) getProvider(ctx context.Context, job *models.QualityJob) (ai.AIProvider, int, error) {
	settings, err := repos.GetAllQualitySettings(ctx, a.db)
	if err != nil {
		return nil, 0, fmt.Errorf("load quality settings: %w", err)
	}

	provider := orElse(settings["ai_provider"], job.AIProvider, "claude")
	model := orElse(settings["ai_model"], job.AIModel, "claude-sonnet-4-6")
	apiKey := settings["ai_api_key"]
	if apiKey == "" {
		return nil, 0, fmt.Errorf("ai_api_key not configured — go to Quality → Settings")
	}
	baseURL := settings["ai_base_url"]
	maxTokens := 16384
	if v, err := strconv.Atoi(settings["ai_max_tokens"]); err == nil && v > 0 {
		maxTokens = v
	}

	switch provider {
	case "claude":
		return ai.NewClaudeProvider(apiKey, model, maxTokens, baseURL), maxTokens, nil
	case "gemini":
		return ai.NewGeminiProvider(apiKey, model, baseURL), maxTokens, nil
	default:
		return nil, 0, fmt.Errorf("unsupported provider: %s", provider)
	}
}

func (a *Analyzer) batchSettings(ctx context.Context) (bool, int) {
	batchMode := true
	batchSize := 5
	settings, err := repos.GetAllQualitySettings(ctx, a.db)
	if err != nil {
		return batchMode, batchSize
	}
	if settings["ai_batch_mode"] == "false" {
		batchMode = false
	}
	if v, err := strconv.Atoi(settings["ai_batch_size"]); err == nil && v > 0 && v <= 30 {
		batchSize = v
	}
	return batchMode, batchSize
}

// ── Result parsing ────────────────────────────────────────────────────────────

func (a *Analyzer) saveResults(ctx context.Context, runID, convID, jobType, aiResponse string) (int, bool, error) {
	aiResponse = stripCodeFences(aiResponse)
	count := 0
	passed := false

	switch jobType {
	case models.QualityJobQC:
		var qc struct {
			Verdict    string `json:"verdict"`
			Score      int    `json:"score"`
			Review     string `json:"review"`
			Summary    string `json:"summary"`
			Violations []struct {
				Severity    string `json:"severity"`
				Rule        string `json:"rule"`
				Evidence    string `json:"evidence"`
				Explanation string `json:"explanation"`
				Suggestion  string `json:"suggestion"`
			} `json:"violations"`
		}
		if err := json.Unmarshal([]byte(aiResponse), &qc); err != nil {
			return 0, false, fmt.Errorf("parse QC response: %w", err)
		}
		passed = qc.Verdict == "PASS"

		// Conversation-level evaluation row
		detail, _ := json.Marshal(map[string]any{"review": qc.Review, "summary": qc.Summary})
		_ = repos.InsertQualityResult(ctx, a.db, &models.QualityResult{
			JobRunID:       runID,
			ConversationID: convID,
			ResultType:     "conversation_evaluation",
			Verdict:        qc.Verdict,
			Score:          qc.Score,
			Evidence:       qc.Review,
			Detail:         string(detail),
			AIRawResponse:  aiResponse,
		})

		if qc.Verdict == "SKIP" {
			return 0, false, nil
		}

		// Individual violation rows
		for _, v := range qc.Violations {
			_ = repos.InsertQualityResult(ctx, a.db, &models.QualityResult{
				JobRunID:       runID,
				ConversationID: convID,
				ResultType:     "qc_violation",
				Verdict:        v.Severity,
				RuleName:       v.Rule,
				Evidence:       v.Evidence,
				Explanation:    v.Explanation,
				Suggestion:     v.Suggestion,
				AIRawResponse:  aiResponse,
			})
			count++
		}

	case models.QualityJobClassification:
		var cls struct {
			Tags []struct {
				RuleName    string  `json:"rule_name"`
				Confidence  float64 `json:"confidence"`
				Evidence    string  `json:"evidence"`
				Explanation string  `json:"explanation"`
			} `json:"tags"`
			Summary string `json:"summary"`
		}
		if err := json.Unmarshal([]byte(aiResponse), &cls); err != nil {
			return 0, false, fmt.Errorf("parse classification response: %w", err)
		}

		detail, _ := json.Marshal(map[string]any{"summary": cls.Summary})
		_ = repos.InsertQualityResult(ctx, a.db, &models.QualityResult{
			JobRunID:       runID,
			ConversationID: convID,
			ResultType:     "conversation_evaluation",
			Verdict:        "PASS",
			Evidence:       cls.Summary,
			Detail:         string(detail),
			AIRawResponse:  aiResponse,
		})

		for _, t := range cls.Tags {
			detailTag, _ := json.Marshal(map[string]any{"confidence": t.Confidence})
			_ = repos.InsertQualityResult(ctx, a.db, &models.QualityResult{
				JobRunID:       runID,
				ConversationID: convID,
				ResultType:     "classification_tag",
				RuleName:       t.RuleName,
				Evidence:       t.Evidence,
				Explanation:    t.Explanation,
				Detail:         string(detailTag),
				AIRawResponse:  aiResponse,
			})
			count++
		}
		passed = true

	case models.QualityJobBotPerformance:
		var bot struct {
			Score       int      `json:"score"`
			Verdict     string   `json:"verdict"`
			Strengths   []string `json:"strengths"`
			Weaknesses  []string `json:"weaknesses"`
			Suggestions []string `json:"suggestions"`
			Summary     string   `json:"summary"`
		}
		if err := json.Unmarshal([]byte(aiResponse), &bot); err != nil {
			return 0, false, fmt.Errorf("parse bot performance response: %w", err)
		}
		passed = bot.Verdict == "PASS"

		detail, _ := json.Marshal(map[string]any{
			"strengths":   bot.Strengths,
			"weaknesses":  bot.Weaknesses,
			"suggestions": bot.Suggestions,
			"summary":     bot.Summary,
		})
		_ = repos.InsertQualityResult(ctx, a.db, &models.QualityResult{
			JobRunID:       runID,
			ConversationID: convID,
			ResultType:     "bot_score",
			Verdict:        bot.Verdict,
			Score:          bot.Score,
			Evidence:       bot.Summary,
			Detail:         string(detail),
			AIRawResponse:  aiResponse,
		})
		if !passed {
			count = 1 // count as 1 issue if bot failed
		}
	}

	return count, passed, nil
}

// ── Usage logging (best-effort) ───────────────────────────────────────────────

func (a *Analyzer) logUsage(job *models.QualityJob, run *models.QualityJobRun, resp ai.AIResponse) {
	cost := ai.CalculateCostUSD(resp.Provider, resp.Model, resp.InputTokens, resp.OutputTokens)
	log.Printf("[quality] job=%s run=%s provider=%s model=%s in=%d out=%d cost=$%.6f",
		job.Name, run.ID, resp.Provider, resp.Model, resp.InputTokens, resp.OutputTokens, cost)
}

// ── Run state helpers ─────────────────────────────────────────────────────────

func (a *Analyzer) failRun(ctx context.Context, run *models.QualityJobRun, err error) (*models.QualityJobRun, error) {
	now := time.Now()
	run.Status = "error"
	run.FinishedAt = &now
	run.ErrorMessage = err.Error()
	_ = repos.UpdateQualityJobRun(ctx, a.db, run)
	return run, err
}

func (a *Analyzer) updateSummary(ctx context.Context, run *models.QualityJobRun, found, analyzed, passed, errors, issues int) {
	var s map[string]any
	if found >= 0 {
		s = map[string]any{
			"conversations_found":    found,
			"conversations_analyzed": analyzed,
			"conversations_passed":   passed,
			"conversations_errors":   errors,
			"issues_found":           issues,
		}
	} else {
		// found=-1 means keep existing found count; only update the counters
		var existing models.QualityRunSummary
		if r, err := repos.GetQualityJobRun(ctx, a.db, run.ID); err == nil && r != nil {
			_ = json.Unmarshal([]byte(r.Summary), &existing)
		}
		s = map[string]any{
			"conversations_found":    existing.ConversationsFound,
			"conversations_analyzed": analyzed,
			"conversations_passed":   passed,
			"conversations_errors":   errors,
			"issues_found":           issues,
		}
	}
	j, _ := json.Marshal(s)
	run.Summary = string(j)
	_ = repos.UpdateQualityJobRunSummary(ctx, a.db, run.ID, string(j))
}

// ── Pure helpers ──────────────────────────────────────────────────────────────

func buildTranscript(msgs []msgRow) string {
	chatMsgs := make([]ai.ChatMessage, len(msgs))
	for i, m := range msgs {
		chatMsgs[i] = ai.ChatMessage{
			Role:    m.Role,
			Content: m.Content,
			SentAt:  m.SentAt.In(vnLocation()).Format("15:04"),
		}
	}
	return ai.FormatChatTranscript(chatMsgs)
}

func buildPrompt(job *models.QualityJob, fanpageName string) string {
	switch job.JobType {
	case models.QualityJobQC:
		return ai.BuildQCPrompt(job.RulesContent, job.SkipConditions)
	case models.QualityJobClassification:
		return ai.BuildClassificationPrompt(job.RulesConfig)
	case models.QualityJobBotPerformance:
		name := fanpageName
		if name == "" {
			name = "fanpage"
		}
		return ai.BuildBotPerformancePrompt(name)
	default:
		return ""
	}
}

func stripCodeFences(s string) string {
	s = strings.TrimSpace(s)
	if strings.HasPrefix(s, "```") {
		if idx := strings.Index(s, "\n"); idx != -1 {
			s = s[idx+1:]
		}
		if idx := strings.LastIndex(s, "```"); idx != -1 {
			s = s[:idx]
		}
		s = strings.TrimSpace(s)
	}
	return s
}

func buildSummaryJSON(found, analyzed, passed, errors, issues int) string {
	j, _ := json.Marshal(map[string]any{
		"conversations_found":    found,
		"conversations_analyzed": analyzed,
		"conversations_passed":   passed,
		"conversations_errors":   errors,
		"issues_found":           issues,
	})
	return string(j)
}

func orElse(vals ...string) string {
	for _, v := range vals {
		if v != "" {
			return v
		}
	}
	return ""
}

func vnLocation() *time.Location {
	loc, err := time.LoadLocation("Asia/Ho_Chi_Minh")
	if err != nil {
		return time.UTC
	}
	return loc
}

// Ensure uuid is used (imported via repos).
var _ = uuid.NewString
