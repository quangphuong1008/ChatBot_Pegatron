// Package handlers — internal endpoints consumed by the AI (Python/LangGraph) service.
// These are NOT exposed to the public internet; they sit behind RequireAPIKey middleware.
package handlers

import (
	"database/sql"
	"encoding/json"
	"net/http"

	"social-service/internal/httpx"
	"social-service/internal/models"
	"social-service/internal/repos"
)

// ── POST /internal/messages ──────────────────────────────────────────────────
// AI service calls this to log its own reply and any media it sent.
//
// Body:
//
//	{
//	  "conversationId": "...",
//	  "role":           "bot",      // "bot" | "admin"
//	  "type":           "text",     // "text" | "image" | "audio"
//	  "content":        "...",
//	  "mediaUrl":       ""          // optional
//	}
func LogBotMessage(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var body struct {
			ConversationID string `json:"conversationId"`
			Role           string `json:"role"`
			Type           string `json:"type"`
			Content        string `json:"content"`
			MediaURL       string `json:"mediaUrl"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}
		if body.ConversationID == "" || body.Content == "" {
			httpx.BadRequest(w, "conversationId and content required")
			return
		}
		if body.Role == "" {
			body.Role = models.RoleBot
		}
		if body.Type == "" {
			body.Type = models.TypeText
		}

		if err := repos.InsertMessage(r.Context(), db, body.ConversationID, body.Role, body.Type, body.Content, body.MediaURL); err != nil {
			httpx.InternalError(w)
			return
		}
		w.WriteHeader(http.StatusCreated)
	}
}

// ── POST /internal/leads ─────────────────────────────────────────────────────
// AI service calls this when it detects a phone number in a conversation.
//
// Body:
//
//	{
//	  "customerId":     "...",
//	  "fanpageId":      "...",
//	  "conversationId": "...",
//	  "phone":          "0901234567"
//	}
func CreateLead(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var body struct {
			CustomerID     string `json:"customerId"`
			FanpageID      string `json:"fanpageId"`
			ConversationID string `json:"conversationId"`
			Phone          string `json:"phone"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil {
			httpx.BadRequest(w, "invalid body")
			return
		}
		if body.CustomerID == "" || body.Phone == "" {
			httpx.BadRequest(w, "customerId and phone required")
			return
		}

		if err := repos.UpsertLead(r.Context(), db, body.CustomerID, body.FanpageID, body.ConversationID, body.Phone); err != nil {
			httpx.InternalError(w)
			return
		}

		// Also update customer phone
		c, _ := repos.GetCustomer(r.Context(), db, body.CustomerID)
		if c != nil && c.Phone == "" {
			_ = repos.UpdateCustomer(r.Context(), db, body.CustomerID,
				c.Name, body.Phone, c.FunnelStage, c.Notes, c.LeadScore)
		}

		w.WriteHeader(http.StatusCreated)
	}
}

// ── PATCH /internal/customers/:id ────────────────────────────────────────────
// AI service calls this to update customer profile after enrichment
// (e.g. name resolved from FB API, funnel stage updated, lead score raised).
//
// Body: any subset of { name, phone, funnelStage, notes, leadScore }
func UpdateCustomerInternal(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		// Re-use the same logic as the dashboard PATCH but without requiring chi URL param
		// via a custom header or body field so the AI service can call it simply.
		var body struct {
			CustomerID  string `json:"customerId"`
			Name        string `json:"name"`
			Phone       string `json:"phone"`
			FunnelStage string `json:"funnelStage"`
			Notes       string `json:"notes"`
			LeadScore   *int   `json:"leadScore"`
		}
		if err := json.NewDecoder(r.Body).Decode(&body); err != nil || body.CustomerID == "" {
			httpx.BadRequest(w, "customerId required")
			return
		}

		c, err := repos.GetCustomer(r.Context(), db, body.CustomerID)
		if err != nil || c == nil {
			httpx.NotFound(w)
			return
		}

		name  := orElse(body.Name, c.Name)
		phone := orElse(body.Phone, c.Phone)
		stage := orElse(body.FunnelStage, c.FunnelStage)
		notes := orElse(body.Notes, c.Notes)
		score := c.LeadScore
		if body.LeadScore != nil {
			score = *body.LeadScore
		}

		if err := repos.UpdateCustomer(r.Context(), db, body.CustomerID, name, phone, stage, notes, score); err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, map[string]string{"id": body.CustomerID})
	}
}

// ── GET /internal/fanpages/:pageId/config ────────────────────────────────────
// AI service fetches fanpage bot config (access token, handoff minutes, etc.)
// to decide how to respond and which Zalo group to notify.
func GetFanpageConfig(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		// pageId is the external page ID (FB pageId or Zalo OA ID), not our UUID
		pageID := r.URL.Query().Get("pageId")
		if pageID == "" {
			httpx.BadRequest(w, "pageId query param required")
			return
		}

		var fp models.Fanpage
		err := db.QueryRowContext(r.Context(),
			`SELECT id, name, channel, page_id, access_token, bot_enabled,
			        handoff_minutes, zalo_notify_phone
			 FROM fanpages WHERE page_id = ? LIMIT 1`, pageID,
		).Scan(&fp.ID, &fp.Name, &fp.Channel, &fp.PageID, &fp.AccessToken,
			&fp.BotEnabled, &fp.HandoffMinutes, &fp.ZaloNotifyPhone)
		if err == sql.ErrNoRows {
			httpx.NotFound(w)
			return
		}
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, fp)
	}
}

// ── GET /internal/customers/:psid ────────────────────────────────────────────
// AI service fetches full customer profile (name, stage, history) to build prompt.
func GetCustomerByPSID(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		psid      := r.URL.Query().Get("psid")
		zaloID    := r.URL.Query().Get("zaloId")
		fanpageID := r.URL.Query().Get("fanpageId")

		if fanpageID == "" || (psid == "" && zaloID == "") {
			httpx.BadRequest(w, "fanpageId and (psid or zaloId) required")
			return
		}

		channel := models.ChannelMessenger
		senderID := psid
		if zaloID != "" {
			channel = models.ChannelZalo
			senderID = zaloID
		}

		c, err := repos.UpsertCustomer(r.Context(), db, fanpageID, senderID, channel)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		httpx.OK(w, c)
	}
}
