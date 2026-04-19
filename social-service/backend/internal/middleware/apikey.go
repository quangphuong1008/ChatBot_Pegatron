package middleware

import (
	"net/http"

	"social-service/internal/httpx"
)

// RequireAPIKey protects internal routes used by the AI service.
// Pass the key via header:  X-Internal-Key: <key>
func RequireAPIKey(key string) func(http.Handler) http.Handler {
	return func(next http.Handler) http.Handler {
		return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			if key == "" {
				// API key not configured — allow (dev mode)
				next.ServeHTTP(w, r)
				return
			}
			got := r.Header.Get("X-Internal-Key")
			if got != key {
				httpx.Error(w, http.StatusUnauthorized, "invalid api key")
				return
			}
			next.ServeHTTP(w, r)
		})
	}
}
