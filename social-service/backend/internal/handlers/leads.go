package handlers

import (
	"database/sql"
	"encoding/json"
	"net/http"

	"github.com/go-chi/chi/v5"

	"social-service/internal/httpx"
	"social-service/internal/repos"
)

func ListLeads(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		q := r.URL.Query()
		status    := q.Get("status")
		fanpageID := q.Get("fanpageId")
		limit     := queryInt(q.Get("limit"), 50)
		offset    := queryInt(q.Get("offset"), 0)

		list, err := repos.ListLeads(r.Context(), db, status, fanpageID, limit, offset)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, list)
	}
}

func UpdateLead(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")

		var body struct {
			Status string `json:"status"`
			Note   string `json:"note"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil || body.Status == "" {
			httpx.BadRequest(w, "status required")
			return
		}

		if err := repos.UpdateLeadStatus(r.Context(), db, id, body.Status, body.Note); err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, map[string]string{"id": id, "status": body.Status})
	}
}
