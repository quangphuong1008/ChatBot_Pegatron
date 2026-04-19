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

func ListMedia(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		fanpageID := r.URL.Query().Get("fanpageId")
		category  := r.URL.Query().Get("category")

		list, err := repos.ListMedia(r.Context(), db, fanpageID, category)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, list)
	}
}

func GetMediaItem(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		m, err := repos.GetMedia(r.Context(), db, id)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		if m == nil {
			httpx.NotFound(w)
			return
		}
		httpx.OK(w, m)
	}
}

func CreateMedia(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var m models.MediaItem
		if err := json.NewDecoder(r.Body).Decode(&m); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}
		if m.Name == "" || m.Category == "" || m.URL == "" {
			httpx.BadRequest(w, "name, category, url required")
			return
		}

		created, err := repos.CreateMedia(r.Context(), db, &m)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.Created(w, created)
	}
}

func UpdateMedia(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")

		existing, err := repos.GetMedia(r.Context(), db, id)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		if existing == nil {
			httpx.NotFound(w)
			return
		}

		var body struct {
			Name     string   `json:"name"`
			Category string   `json:"category"`
			URL      string   `json:"url"`
			MimeType string   `json:"mimeType"`
			Tags     []string `json:"tags"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}

		// Merge — keep existing if empty
		name     := orElse(body.Name, existing.Name)
		category := orElse(body.Category, string(existing.Category))
		url      := orElse(body.URL, existing.URL)
		mimeType := orElse(body.MimeType, existing.MimeType)
		tags     := body.Tags
		if tags == nil {
			tags = existing.Tags
		}

		if err := repos.UpdateMedia(r.Context(), db, id, name, category, url, mimeType, tags); err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, map[string]string{"id": id})
	}
}

func DeleteMedia(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		id := chi.URLParam(r, "id")
		if err := repos.DeleteMedia(r.Context(), db, id); err != nil {
			httpx.InternalError(w)
			return
		}
		w.WriteHeader(http.StatusNoContent)
	}
}
