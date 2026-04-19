package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

// ── Quality Settings ──────────────────────────────────────────────────────────

func GetQualitySetting(ctx context.Context, db *sql.DB, key string) (string, error) {
	var value string
	err := db.QueryRowContext(ctx, `SELECT value FROM quality_settings WHERE `+"`key`"+` = ?`, key).Scan(&value)
	if err == sql.ErrNoRows {
		return "", nil
	}
	return value, err
}

func SetQualitySetting(ctx context.Context, db *sql.DB, key, value string) error {
	_, err := db.ExecContext(ctx,
		"INSERT INTO quality_settings (`key`, value, updated_at) VALUES (?, ?, ?) ON DUPLICATE KEY UPDATE value=?, updated_at=?",
		key, value, time.Now(), value, time.Now(),
	)
	return err
}

func GetAllQualitySettings(ctx context.Context, db *sql.DB) (map[string]string, error) {
	rows, err := db.QueryContext(ctx, "SELECT `key`, value FROM quality_settings")
	if err != nil {
		return nil, err
	}
	defer rows.Close()
	out := make(map[string]string)
	for rows.Next() {
		var k, v string
		if err := rows.Scan(&k, &v); err != nil {
			return nil, err
		}
		out[k] = v
	}
	return out, rows.Err()
}

// ── Quality Jobs ──────────────────────────────────────────────────────────────

func ListQualityJobs(ctx context.Context, db *sql.DB) ([]*models.QualityJob, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, fanpage_id, name, job_type, rules_content, rules_config,
		        skip_conditions, ai_provider, ai_model,
		        schedule_type, schedule_cron, output_config,
		        active, last_run_at, last_run_status, created_at, updated_at
		 FROM quality_jobs ORDER BY created_at DESC`,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.QualityJob
	for rows.Next() {
		j := &models.QualityJob{}
		if err := rows.Scan(
			&j.ID, &j.FanpageID, &j.Name, &j.JobType,
			&j.RulesContent, &j.RulesConfig, &j.SkipConditions,
			&j.AIProvider, &j.AIModel,
			&j.ScheduleType, &j.ScheduleCron, &j.OutputConfig,
			&j.Active, &j.LastRunAt, &j.LastRunStatus,
			&j.CreatedAt, &j.UpdatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, j)
	}
	return list, rows.Err()
}

func GetQualityJob(ctx context.Context, db *sql.DB, id string) (*models.QualityJob, error) {
	j := &models.QualityJob{}
	err := db.QueryRowContext(ctx,
		`SELECT id, fanpage_id, name, job_type, rules_content, rules_config,
		        skip_conditions, ai_provider, ai_model,
		        schedule_type, schedule_cron, output_config,
		        active, last_run_at, last_run_status, created_at, updated_at
		 FROM quality_jobs WHERE id = ?`, id,
	).Scan(
		&j.ID, &j.FanpageID, &j.Name, &j.JobType,
		&j.RulesContent, &j.RulesConfig, &j.SkipConditions,
		&j.AIProvider, &j.AIModel,
		&j.ScheduleType, &j.ScheduleCron, &j.OutputConfig,
		&j.Active, &j.LastRunAt, &j.LastRunStatus,
		&j.CreatedAt, &j.UpdatedAt,
	)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return j, err
}

func CreateQualityJob(ctx context.Context, db *sql.DB, j *models.QualityJob) error {
	j.ID = uuid.NewString()
	now := time.Now()
	j.CreatedAt = now
	j.UpdatedAt = now
	if j.OutputConfig == "" {
		j.OutputConfig = "[]"
	}
	_, err := db.ExecContext(ctx,
		`INSERT INTO quality_jobs
		 (id, fanpage_id, name, job_type, rules_content, rules_config,
		  skip_conditions, ai_provider, ai_model,
		  schedule_type, schedule_cron, output_config,
		  active, last_run_at, last_run_status, created_at, updated_at)
		 VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)`,
		j.ID, j.FanpageID, j.Name, j.JobType,
		j.RulesContent, j.RulesConfig, j.SkipConditions,
		j.AIProvider, j.AIModel,
		j.ScheduleType, j.ScheduleCron, j.OutputConfig,
		j.Active, j.LastRunAt, j.LastRunStatus,
		j.CreatedAt, j.UpdatedAt,
	)
	return err
}

func UpdateQualityJob(ctx context.Context, db *sql.DB, j *models.QualityJob) error {
	j.UpdatedAt = time.Now()
	_, err := db.ExecContext(ctx,
		`UPDATE quality_jobs
		 SET fanpage_id=?, name=?, job_type=?, rules_content=?, rules_config=?,
		     skip_conditions=?, ai_provider=?, ai_model=?,
		     schedule_type=?, schedule_cron=?, output_config=?,
		     active=?, updated_at=?
		 WHERE id=?`,
		j.FanpageID, j.Name, j.JobType, j.RulesContent, j.RulesConfig,
		j.SkipConditions, j.AIProvider, j.AIModel,
		j.ScheduleType, j.ScheduleCron, j.OutputConfig,
		j.Active, j.UpdatedAt, j.ID,
	)
	return err
}

func DeleteQualityJob(ctx context.Context, db *sql.DB, id string) error {
	_, err := db.ExecContext(ctx, `DELETE FROM quality_jobs WHERE id = ?`, id)
	return err
}

func UpdateQualityJobLastRun(ctx context.Context, db *sql.DB, jobID, status string, at time.Time) error {
	_, err := db.ExecContext(ctx,
		`UPDATE quality_jobs SET last_run_at=?, last_run_status=?, updated_at=? WHERE id=?`,
		at, status, at, jobID,
	)
	return err
}

// FindActiveBotPerformanceJob returns the best active bot_performance job for a fanpage.
// Prefers fanpage-specific job; falls back to global (fanpage_id = '') if none found.
func FindActiveBotPerformanceJob(ctx context.Context, db *sql.DB, fanpageID string) (*models.QualityJob, error) {
	scan := func(row *sql.Row) (*models.QualityJob, error) {
		j := &models.QualityJob{}
		err := row.Scan(
			&j.ID, &j.FanpageID, &j.Name, &j.JobType,
			&j.RulesContent, &j.RulesConfig, &j.SkipConditions,
			&j.AIProvider, &j.AIModel,
			&j.ScheduleType, &j.ScheduleCron, &j.OutputConfig,
			&j.Active, &j.LastRunAt, &j.LastRunStatus,
			&j.CreatedAt, &j.UpdatedAt,
		)
		if err == sql.ErrNoRows {
			return nil, nil
		}
		return j, err
	}

	const q = `SELECT id, fanpage_id, name, job_type, rules_content, rules_config,
	                   skip_conditions, ai_provider, ai_model,
	                   schedule_type, schedule_cron, output_config,
	                   active, last_run_at, last_run_status, created_at, updated_at
	            FROM quality_jobs
	            WHERE active = 1 AND job_type = 'bot_performance' AND fanpage_id = ?
	            LIMIT 1`

	// 1. Fanpage-specific job
	if fanpageID != "" {
		if j, err := scan(db.QueryRowContext(ctx, q, fanpageID)); err != nil || j != nil {
			return j, err
		}
	}
	// 2. Global job (fanpage_id = '')
	return scan(db.QueryRowContext(ctx, q, ""))
}

func ListActiveQualityCronJobs(ctx context.Context, db *sql.DB) ([]*models.QualityJob, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, fanpage_id, name, job_type, rules_content, rules_config,
		        skip_conditions, ai_provider, ai_model,
		        schedule_type, schedule_cron, output_config,
		        active, last_run_at, last_run_status, created_at, updated_at
		 FROM quality_jobs WHERE active=1 AND schedule_type='cron' AND schedule_cron != ''`,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.QualityJob
	for rows.Next() {
		j := &models.QualityJob{}
		if err := rows.Scan(
			&j.ID, &j.FanpageID, &j.Name, &j.JobType,
			&j.RulesContent, &j.RulesConfig, &j.SkipConditions,
			&j.AIProvider, &j.AIModel,
			&j.ScheduleType, &j.ScheduleCron, &j.OutputConfig,
			&j.Active, &j.LastRunAt, &j.LastRunStatus,
			&j.CreatedAt, &j.UpdatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, j)
	}
	return list, rows.Err()
}

// ── Quality Job Runs ──────────────────────────────────────────────────────────

func CreateQualityJobRun(ctx context.Context, db *sql.DB, r *models.QualityJobRun) error {
	r.ID = uuid.NewString()
	r.CreatedAt = time.Now()
	_, err := db.ExecContext(ctx,
		`INSERT INTO quality_job_runs
		 (id, job_id, status, triggered_by, started_at, finished_at, summary, error_message, created_at)
		 VALUES (?,?,?,?,?,?,?,?,?)`,
		r.ID, r.JobID, r.Status, r.TriggeredBy,
		r.StartedAt, r.FinishedAt, r.Summary, r.ErrorMessage, r.CreatedAt,
	)
	return err
}

func UpdateQualityJobRun(ctx context.Context, db *sql.DB, r *models.QualityJobRun) error {
	_, err := db.ExecContext(ctx,
		`UPDATE quality_job_runs
		 SET status=?, finished_at=?, summary=?, error_message=?
		 WHERE id=?`,
		r.Status, r.FinishedAt, r.Summary, r.ErrorMessage, r.ID,
	)
	return err
}

// UpdateQualityJobRunSummary updates only the summary field (for live progress polling).
func UpdateQualityJobRunSummary(ctx context.Context, db *sql.DB, runID, summary string) error {
	_, err := db.ExecContext(ctx,
		`UPDATE quality_job_runs SET summary=? WHERE id=?`,
		summary, runID,
	)
	return err
}

func ListQualityJobRuns(ctx context.Context, db *sql.DB, jobID string, limit int) ([]*models.QualityJobRun, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, job_id, status, triggered_by, started_at, finished_at, summary, error_message, created_at
		 FROM quality_job_runs WHERE job_id=? ORDER BY started_at DESC LIMIT ?`,
		jobID, limit,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.QualityJobRun
	for rows.Next() {
		r := &models.QualityJobRun{}
		if err := rows.Scan(
			&r.ID, &r.JobID, &r.Status, &r.TriggeredBy,
			&r.StartedAt, &r.FinishedAt, &r.Summary, &r.ErrorMessage, &r.CreatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, r)
	}
	return list, rows.Err()
}

func GetQualityJobRun(ctx context.Context, db *sql.DB, id string) (*models.QualityJobRun, error) {
	r := &models.QualityJobRun{}
	err := db.QueryRowContext(ctx,
		`SELECT id, job_id, status, triggered_by, started_at, finished_at, summary, error_message, created_at
		 FROM quality_job_runs WHERE id=?`, id,
	).Scan(&r.ID, &r.JobID, &r.Status, &r.TriggeredBy,
		&r.StartedAt, &r.FinishedAt, &r.Summary, &r.ErrorMessage, &r.CreatedAt)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return r, err
}

// MarkStuckRunsFailed marks any job_run stuck in "running" status (e.g. after crash) as failed.
func MarkStuckRunsFailed(ctx context.Context, db *sql.DB) error {
	now := time.Now()
	_, err := db.ExecContext(ctx,
		`UPDATE quality_job_runs
		 SET status='error', finished_at=?, error_message='Gián đoạn do server khởi động lại. Vui lòng chạy lại.'
		 WHERE status='running'`,
		now,
	)
	return err
}

// ── Quality Results ───────────────────────────────────────────────────────────

func InsertQualityResult(ctx context.Context, db *sql.DB, r *models.QualityResult) error {
	r.ID = uuid.NewString()
	r.CreatedAt = time.Now()
	_, err := db.ExecContext(ctx,
		`INSERT INTO quality_results
		 (id, job_run_id, conversation_id, result_type, verdict, score,
		  rule_name, evidence, explanation, suggestion, detail, ai_raw_response, created_at)
		 VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)`,
		r.ID, r.JobRunID, r.ConversationID, r.ResultType, r.Verdict, r.Score,
		r.RuleName, r.Evidence, r.Explanation, r.Suggestion, r.Detail, r.AIRawResponse, r.CreatedAt,
	)
	return err
}

func ListQualityResults(ctx context.Context, db *sql.DB, runID string) ([]*models.QualityResult, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, job_run_id, conversation_id, result_type, verdict, score,
		        rule_name, evidence, explanation, suggestion, detail, ai_raw_response, created_at
		 FROM quality_results WHERE job_run_id=? ORDER BY created_at ASC`,
		runID,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.QualityResult
	for rows.Next() {
		r := &models.QualityResult{}
		if err := rows.Scan(
			&r.ID, &r.JobRunID, &r.ConversationID, &r.ResultType, &r.Verdict, &r.Score,
			&r.RuleName, &r.Evidence, &r.Explanation, &r.Suggestion, &r.Detail, &r.AIRawResponse, &r.CreatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, r)
	}
	return list, rows.Err()
}

func ListQualityResultsByConversation(ctx context.Context, db *sql.DB, convID string) ([]*models.QualityResult, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, job_run_id, conversation_id, result_type, verdict, score,
		        rule_name, evidence, explanation, suggestion, detail, ai_raw_response, created_at
		 FROM quality_results WHERE conversation_id=? ORDER BY created_at DESC`,
		convID,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.QualityResult
	for rows.Next() {
		r := &models.QualityResult{}
		if err := rows.Scan(
			&r.ID, &r.JobRunID, &r.ConversationID, &r.ResultType, &r.Verdict, &r.Score,
			&r.RuleName, &r.Evidence, &r.Explanation, &r.Suggestion, &r.Detail, &r.AIRawResponse, &r.CreatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, r)
	}
	return list, rows.Err()
}
