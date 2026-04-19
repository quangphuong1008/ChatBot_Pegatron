package handlers

import (
	"context"
	"database/sql"
	"encoding/json"
	"log"
	"net/http"

	"github.com/go-chi/chi/v5"
	// "github.com/redis/go-redis/v9"

	"social-service/internal/httpx"
	"social-service/internal/models"
	"social-service/internal/quality"
	"social-service/internal/repos"
)

func ListConversations(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		q := r.URL.Query()
		fanpageID := q.Get("fanpageId")
		status    := q.Get("status")
		limit     := queryInt(q.Get("limit"), 50)
		offset    := queryInt(q.Get("offset"), 0)

		list, err := repos.ListConversations(r.Context(), db, fanpageID, status, limit, offset)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, list)
	}
}

func GetConversation(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		c, err := repos.GetConversation(r.Context(), db, id)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		if c == nil {
			httpx.NotFound(w)
			return
		}
		httpx.OK(w, c)
	}
}

func ListMessages(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		convID := chi.URLParam(r, "id")
		limit  := queryInt(r.URL.Query().Get("limit"), 100)
		offset := queryInt(r.URL.Query().Get("offset"), 0)

		msgs, err := repos.ListMessages(r.Context(), db, convID, limit, offset)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, msgs)
	}
}

// HandoffConversation — admin takeover / release bot
func HandoffConversation(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		convID := chi.URLParam(r, "id")

		conv, err := repos.GetConversation(r.Context(), db, convID)
		if err != nil || conv == nil {
			httpx.NotFound(w)
			return
		}

		var body struct {
			Action string `json:"action"` // "takeover" | "release"
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil || body.Action == "" {
			httpx.BadRequest(w, "action required: takeover | release")
			return
		}

		ctx := context.Background()
		// Redis handoff key disabled.
		// handoffKey := fmt.Sprintf("admin_active:%s", conv.CustomerID)

		switch body.Action {
		case "takeover":
			// Redis-disabled version:
			// fp, _ := repos.GetFanpage(ctx, db, conv.FanpageID)
			// minutes := 30
			// if fp != nil && fp.HandoffMinutes > 0 {
			// 	minutes = fp.HandoffMinutes
			// }
			// rdb.Set(ctx, handoffKey, "1", time.Duration(minutes)*time.Minute)
			repos.SetConversationStatus(ctx, db, convID, models.ConvStatusAdmin, true)

		case "release":
			// rdb.Del(ctx, handoffKey)
			repos.SetConversationStatus(ctx, db, convID, models.ConvStatusActive, false)

		default:
			httpx.BadRequest(w, "unknown action")
			return
		}

		httpx.OK(w, map[string]string{"status": "ok", "action": body.Action})
	}
}

// CloseConversation sets status="closed" and asynchronously triggers bot performance scoring.
func CloseConversation(db *sql.DB, analyzer *quality.Analyzer) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		convID := chi.URLParam(r, "id")

		conv, err := repos.GetConversation(r.Context(), db, convID)
		if err != nil || conv == nil {
			httpx.NotFound(w)
			return
		}
		if conv.Status == models.ConvStatusClosed {
			httpx.OK(w, map[string]string{"status": "ok", "note": "already closed"})
			return
		}

		if err := repos.SetConversationStatus(r.Context(), db, convID, models.ConvStatusClosed, false); err != nil {
			httpx.InternalError(w)
			return
		}

		// Fire bot performance scoring in background (non-blocking).
		go func() {
			ctx := context.Background()
			if err := analyzer.ScoreConversation(ctx, convID, conv.FanpageID); err != nil {
				log.Printf("[quality] ScoreConversation conv=%s: %v", convID, err)
			}
		}()

		httpx.OK(w, map[string]string{"status": "ok"})
	}
}
