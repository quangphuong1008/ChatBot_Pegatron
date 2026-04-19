package handlers

import (
	"database/sql"
	"encoding/json"
	"net/http"

	"github.com/go-chi/chi/v5"

	"social-service/internal/httpx"
	"social-service/internal/models"
	"social-service/internal/repos"
)

func ListFanpages(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		list, err := repos.ListFanpages(r.Context(), db)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, list)
	}
}

func GetFanpage(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		f, err := repos.GetFanpage(r.Context(), db, id)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		if f == nil {
			httpx.NotFound(w)
			return
		}
		httpx.OK(w, f)
	}
}

func CreateFanpage(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var f models.Fanpage
		if err := json.NewDecoder(r.Body).Decode(&f); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}
		if f.Name == "" || f.Channel == "" || f.PageID == "" {
			httpx.BadRequest(w, "name, channel, pageId required")
			return
		}
		created, err := repos.CreateFanpage(r.Context(), db, &f)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.Created(w, created)
	}
}

func UpdateFanpage(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		existing, err := repos.GetFanpage(r.Context(), db, id)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		if existing == nil {
			httpx.NotFound(w)
			return
		}

		var f models.Fanpage
		if err := json.NewDecoder(r.Body).Decode(&f); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}
		f.ID = id
		if f.Name == "" {
			f.Name = existing.Name
		}
		if f.HandoffMinutes == 0 {
			f.HandoffMinutes = existing.HandoffMinutes
		}
		if err := repos.UpdateFanpage(r.Context(), db, &f); err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, f)
	}
}

func DeleteFanpage(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		if err := repos.DeleteFanpage(r.Context(), db, id); err != nil {
			httpx.InternalError(w)
			return
		}
		w.WriteHeader(http.StatusNoContent)
	}
}
