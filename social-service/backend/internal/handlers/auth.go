package handlers

import (
	"bytes"
	"encoding/json"
	"fmt"
	"net/http"

	"social-service/internal/auth"
	"social-service/internal/httpx"
)

type AuthHandler struct {
	JWTSecret  string
	CoreAPIURL string
}

type ssoRequest struct {
	Ticket string `json:"ticket"`
}

type coreVerifyResponse struct {
	User struct {
		ID    int64  `json:"id"`
		Email string `json:"email"`
		Name  string `json:"name"`
	} `json:"user"`
	Error string `json:"error"`
}

func (h *AuthHandler) SSOLogin(w http.ResponseWriter, r *http.Request) {
	var req ssoRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil || req.Ticket == "" {
		httpx.BadRequest(w, "ticket required")
		return
	}

	body, _ := json.Marshal(map[string]string{"ticket": req.Ticket})
	resp, err := http.Post(h.CoreAPIURL+"/api/auth/sso/verify", "application/json", bytes.NewReader(body))
	if err != nil {
		httpx.Error(w, http.StatusBadGateway, "cannot reach core service")
		return
	}
	defer resp.Body.Close()

	var coreResp coreVerifyResponse
	if err := json.NewDecoder(resp.Body).Decode(&coreResp); err != nil || resp.StatusCode != http.StatusOK {
		httpx.Error(w, http.StatusUnauthorized, coreResp.Error)
		return
	}

	userIDStr := fmt.Sprintf("%d", coreResp.User.ID)
	token, err := auth.IssueToken(h.JWTSecret, userIDStr, coreResp.User.Email, coreResp.User.Name)
	if err != nil {
		httpx.InternalError(w)
		return
	}

	httpx.OK(w, map[string]any{
		"token": token,
		"user": map[string]any{
			"id":    userIDStr,
			"email": coreResp.User.Email,
			"name":  coreResp.User.Name,
		},
	})
}
