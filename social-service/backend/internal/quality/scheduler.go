package quality

import (
	"context"
	"database/sql"
	"errors"
	"log"
	"sync"
	"time"

	"github.com/go-co-op/gocron/v2"

	"social-service/internal/models"
	"social-service/internal/repos"
)

// ErrJobNotFound is returned when a requested job ID does not exist.
var ErrJobNotFound = errors.New("quality job not found")

// Scheduler manages cron-based quality jobs and provides manual trigger support.
type Scheduler struct {
	db       *sql.DB
	analyzer *Analyzer
	cron     gocron.Scheduler
	mu       sync.Mutex
	jobs     map[string]gocron.Job // qualityJobID → gocron.Job
}

// NewScheduler creates a Scheduler backed by the given DB and Analyzer.
func NewScheduler(db *sql.DB, analyzer *Analyzer) (*Scheduler, error) {
	s, err := gocron.NewScheduler(gocron.WithLocation(vnLocation()))
	if err != nil {
		return nil, err
	}
	return &Scheduler{
		db:       db,
		analyzer: analyzer,
		cron:     s,
		jobs:     make(map[string]gocron.Job),
	}, nil
}

// Start loads all active cron jobs from the DB and starts the scheduler.
func (s *Scheduler) Start(ctx context.Context) error {
	if err := s.ReloadJobs(ctx); err != nil {
		return err
	}
	s.cron.Start()
	log.Printf("[quality] scheduler started")
	return nil
}

// Stop gracefully shuts down the scheduler.
func (s *Scheduler) Stop() {
	if err := s.cron.Shutdown(); err != nil {
		log.Printf("[quality] scheduler shutdown error: %v", err)
	}
}

// ReloadJobs re-reads quality_jobs from the DB and syncs them into gocron.
// Safe to call at runtime (e.g., after a job is created/updated/deleted via API).
func (s *Scheduler) ReloadJobs(ctx context.Context) error {
	jobs, err := repos.ListActiveQualityCronJobs(ctx, s.db)
	if err != nil {
		return err
	}

	s.mu.Lock()
	defer s.mu.Unlock()

	// Build a set of currently wanted job IDs.
	wanted := make(map[string]bool, len(jobs))
	for _, j := range jobs {
		wanted[j.ID] = true
	}

	// Remove gocron entries for jobs no longer active.
	for id, gj := range s.jobs {
		if !wanted[id] {
			if err := s.cron.RemoveJob(gj.ID()); err != nil {
				log.Printf("[quality] scheduler: failed to remove job %s: %v", id, err)
			}
			delete(s.jobs, id)
			log.Printf("[quality] scheduler: removed job %s", id)
		}
	}

	// Add or refresh jobs.
	for _, j := range jobs {
		if _, exists := s.jobs[j.ID]; exists {
			// Remove existing entry so it is re-registered with latest cron.
			if err := s.cron.RemoveJob(s.jobs[j.ID].ID()); err != nil {
				log.Printf("[quality] scheduler: failed to refresh job %s: %v", j.ID, err)
			}
			delete(s.jobs, j.ID)
		}

		if j.ScheduleCron == "" {
			continue
		}

		captured := j // capture for goroutine
		gj, err := s.cron.NewJob(
			gocron.CronJob(captured.ScheduleCron, false),
			gocron.NewTask(func() {
				s.runJobBackground(captured)
			}),
		)
		if err != nil {
			log.Printf("[quality] scheduler: invalid cron %q for job %s: %v", j.ScheduleCron, j.ID, err)
			continue
		}
		s.jobs[j.ID] = gj
		log.Printf("[quality] scheduler: registered job %q cron=%q", j.Name, j.ScheduleCron)
	}

	return nil
}

// TriggerManual runs a quality job immediately in a goroutine.
// Returns the run ID so the caller can poll for progress.
func (s *Scheduler) TriggerManual(ctx context.Context, jobID string) (string, error) {
	job, err := repos.GetQualityJob(ctx, s.db, jobID)
	if err != nil {
		return "", err
	}
	if job == nil {
		return "", ErrJobNotFound
	}

	run := &models.QualityJobRun{
		JobID:       job.ID,
		Status:      "running",
		TriggeredBy: "manual",
		StartedAt:   time.Now(),
		Summary:     "{}",
	}
	if err := repos.CreateQualityJobRun(ctx, s.db, run); err != nil {
		return "", err
	}

	captured := run
	go func() {
		bgCtx := context.Background()
		if _, err := s.analyzer.runWithRun(bgCtx, job, captured, 0, false); err != nil {
			log.Printf("[quality] manual trigger job=%s run=%s error: %v", jobID, captured.ID, err)
		}
	}()

	return run.ID, nil
}

// TriggerTest runs a test job (5 most-recent conversations) in a goroutine.
func (s *Scheduler) TriggerTest(ctx context.Context, jobID string) (string, error) {
	job, err := repos.GetQualityJob(ctx, s.db, jobID)
	if err != nil {
		return "", err
	}
	if job == nil {
		return "", ErrJobNotFound
	}

	run := &models.QualityJobRun{
		JobID:       job.ID,
		Status:      "running",
		TriggeredBy: "manual",
		StartedAt:   time.Now(),
		Summary:     "{}",
	}
	if err := repos.CreateQualityJobRun(ctx, s.db, run); err != nil {
		return "", err
	}

	captured := run
	go func() {
		bgCtx := context.Background()
		if _, err := s.analyzer.runWithRun(bgCtx, job, captured, 5, true); err != nil {
			log.Printf("[quality] test trigger job=%s run=%s error: %v", jobID, captured.ID, err)
		}
	}()

	return run.ID, nil
}

// ── internal ──────────────────────────────────────────────────────────────────

func (s *Scheduler) runJobBackground(job *models.QualityJob) {
	ctx := context.Background()
	// Re-fetch to get latest settings before running.
	fresh, err := repos.GetQualityJob(ctx, s.db, job.ID)
	if err != nil || fresh == nil || !fresh.Active {
		return
	}
	log.Printf("[quality] cron firing job=%s", fresh.Name)
	if _, err := s.analyzer.RunJob(ctx, fresh); err != nil {
		log.Printf("[quality] cron job=%s error: %v", fresh.Name, err)
	}
}
