package handlers

import (
	"database/sql"
	"encoding/json"
	"errors"
	"net/http"
	"strconv"

	"github.com/go-chi/chi/v5"

	"social-service/internal/httpx"
	"social-service/internal/models"
	"social-service/internal/quality"
	"social-service/internal/repos"
)

// ── Settings ──────────────────────────────────────────────────────────────────

func GetQualitySettings(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		settings, err := repos.GetAllQualitySettings(r.Context(), db)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		// Mask API key in response.
		if v, ok := settings["ai_api_key"]; ok && v != "" {
			settings["ai_api_key"] = "••••••••"
		}
		httpx.JSON(w, http.StatusOK, settings)
	}
}

func UpdateQualitySettings(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var body map[string]string
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil {
			httpx.Error(w, http.StatusBadRequest, "invalid JSON")
			return
		}
		for k, v := range body {
			if err := repos.SetQualitySetting(r.Context(), db, k, v); err != nil {
				httpx.Error(w, http.StatusInternalServerError, err.Error())
				return
			}
		}
		httpx.JSON(w, http.StatusOK, map[string]string{"status": "ok"})
	}
}

// ── Jobs ──────────────────────────────────────────────────────────────────────

func ListQualityJobs(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		jobs, err := repos.ListQualityJobs(r.Context(), db)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusOK, jobs)
	}
}

func GetQualityJob(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		job, err := repos.GetQualityJob(r.Context(), db, id)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		if job == nil {
			httpx.Error(w, http.StatusNotFound, "job not found")
			return
		}
		httpx.JSON(w, http.StatusOK, job)
	}
}

func CreateQualityJob(db *sql.DB, sched *quality.Scheduler) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var job models.QualityJob
		if err := json.NewDecoder(r.Body).Decode(&job); err != nil {
			httpx.Error(w, http.StatusBadRequest, "invalid JSON")
			return
		}
		if err := repos.CreateQualityJob(r.Context(), db, &job); err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		// Reload cron if this is an active cron job.
		if job.Active && job.ScheduleType == "cron" {
			_ = sched.ReloadJobs(r.Context())
		}
		httpx.JSON(w, http.StatusCreated, job)
	}
}

func UpdateQualityJob(db *sql.DB, sched *quality.Scheduler) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		existing, err := repos.GetQualityJob(r.Context(), db, id)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		if existing == nil {
			httpx.Error(w, http.StatusNotFound, "job not found")
			return
		}

		if err := json.NewDecoder(r.Body).Decode(existing); err != nil {
			httpx.Error(w, http.StatusBadRequest, "invalid JSON")
			return
		}
		existing.ID = id // prevent ID override from body

		if err := repos.UpdateQualityJob(r.Context(), db, existing); err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		_ = sched.ReloadJobs(r.Context())
		httpx.JSON(w, http.StatusOK, existing)
	}
}

func DeleteQualityJob(db *sql.DB, sched *quality.Scheduler) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		if err := repos.DeleteQualityJob(r.Context(), db, id); err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		_ = sched.ReloadJobs(r.Context())
		w.WriteHeader(http.StatusNoContent)
	}
}

// ── Triggers ──────────────────────────────────────────────────────────────────

func TriggerQualityJob(db *sql.DB, sched *quality.Scheduler) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		runID, err := sched.TriggerManual(r.Context(), id)
		if err != nil {
			if errors.Is(err, quality.ErrJobNotFound) {
				httpx.Error(w, http.StatusNotFound, "job not found")
				return
			}
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusAccepted, map[string]string{"run_id": runID})
	}
}

func TestQualityJob(db *sql.DB, sched *quality.Scheduler) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		runID, err := sched.TriggerTest(r.Context(), id)
		if err != nil {
			if errors.Is(err, quality.ErrJobNotFound) {
				httpx.Error(w, http.StatusNotFound, "job not found")
				return
			}
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusAccepted, map[string]string{"run_id": runID})
	}
}

// ── Runs ──────────────────────────────────────────────────────────────────────

func ListQualityJobRuns(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		jobID := chi.URLParam(r, "id")
		limit := 20
		if v := r.URL.Query().Get("limit"); v != "" {
			if n, err := strconv.Atoi(v); err == nil && n > 0 && n <= 100 {
				limit = n
			}
		}
		runs, err := repos.ListQualityJobRuns(r.Context(), db, jobID, limit)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusOK, runs)
	}
}

func GetQualityJobRun(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		runID := chi.URLParam(r, "runId")
		run, err := repos.GetQualityJobRun(r.Context(), db, runID)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		if run == nil {
			httpx.Error(w, http.StatusNotFound, "run not found")
			return
		}
		httpx.JSON(w, http.StatusOK, run)
	}
}

func ListQualityResults(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		runID := chi.URLParam(r, "runId")
		results, err := repos.ListQualityResults(r.Context(), db, runID)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusOK, results)
	}
}

// ListQualityResultsByConv returns quality results for a specific conversation (all runs).
func ListQualityResultsByConv(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		convID := chi.URLParam(r, "convId")
		results, err := repos.ListQualityResultsByConversation(r.Context(), db, convID)
		if err != nil {
			httpx.Error(w, http.StatusInternalServerError, err.Error())
			return
		}
		httpx.JSON(w, http.StatusOK, results)
	}
}
