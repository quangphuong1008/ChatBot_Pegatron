package handlers

import (
	"database/sql"
	"encoding/json"
	"net/http"
	"strconv"

	"github.com/go-chi/chi/v5"

	"social-service/internal/httpx"
	"social-service/internal/repos"
)

func ListCustomers(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		q := r.URL.Query()
		fanpageID := q.Get("fanpageId")
		stage     := q.Get("stage")
		search    := q.Get("search")
		limit     := queryInt(q.Get("limit"), 50)
		offset    := queryInt(q.Get("offset"), 0)

		list, err := repos.ListCustomers(r.Context(), db, fanpageID, stage, search, limit, offset)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, list)
	}
}

func GetCustomer(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		c, err := repos.GetCustomer(r.Context(), db, id)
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

func UpdateCustomer(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		c, err := repos.GetCustomer(r.Context(), db, id)
		if err != nil || c == nil {
			httpx.NotFound(w)
			return
		}

		var body struct {
			Name        string `json:"name"`
			Phone       string `json:"phone"`
			FunnelStage string `json:"funnelStage"`
			Notes       string `json:"notes"`
			LeadScore   int    `json:"leadScore"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}

		// Merge — keep existing if field empty
		name  := orElse(body.Name, c.Name)
		phone := orElse(body.Phone, c.Phone)
		stage := orElse(body.FunnelStage, c.FunnelStage)
		notes := orElse(body.Notes, c.Notes)
		score := body.LeadScore
		if score == 0 {
			score = c.LeadScore
		}

		if err := repos.UpdateCustomer(r.Context(), db, id, name, phone, stage, notes, score); err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, map[string]string{"id": id})
	}
}

func queryInt(s string, def int) int {
	if v, err := strconv.Atoi(s); err == nil && v > 0 {
		return v
	}
	return def
}

func orElse(a, b string) string {
	if a != "" {
		return a
	}
	return b
}
