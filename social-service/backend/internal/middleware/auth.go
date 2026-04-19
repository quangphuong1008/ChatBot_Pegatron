package middleware

import (
	"context"
	"net/http"
	"strings"

	"social-service/internal/auth"
	"social-service/internal/httpx"
)

type contextKey string

const ClaimsKey contextKey = "claims"

func RequireAuth(jwtSecret string) func(http.Handler) http.Handler {
	return func(next http.Handler) http.Handler {
		return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
			hdr := r.Header.Get("Authorization")
			if !strings.HasPrefix(hdr, "Bearer ") {
				httpx.Error(w, http.StatusUnauthorized, "unauthorized")
				return
			}
			token := strings.TrimPrefix(hdr, "Bearer ")
			claims, err := auth.ParseToken(jwtSecret, token)
			if err != nil {
				httpx.Error(w, http.StatusUnauthorized, "invalid token")
				return
			}
			ctx := context.WithValue(r.Context(), ClaimsKey, claims)
			next.ServeHTTP(w, r.WithContext(ctx))
		})
	}
}

func ClaimsFrom(ctx context.Context) *auth.Claims {
	c, _ := ctx.Value(ClaimsKey).(*auth.Claims)
	return c
}
