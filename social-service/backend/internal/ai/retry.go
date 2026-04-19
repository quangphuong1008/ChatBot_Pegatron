package ai

import (
	"context"
	"fmt"
	"log"
	"net/http"
	"strings"
	"time"
)

const (
	maxRetries     = 3
	initialBackoff = 5 * time.Second
)

// retryableError reports whether err is transient and worth retrying.
func retryableError(err error) bool {
	if err == nil {
		return false
	}
	msg := err.Error()
	// Rate-limit / quota
	if strings.Contains(msg, "429") || strings.Contains(msg, "rate") || strings.Contains(msg, "Rate") ||
		strings.Contains(msg, "RESOURCE_EXHAUSTED") || strings.Contains(msg, "quota") {
		return true
	}
	// Server errors
	if strings.Contains(msg, "500") || strings.Contains(msg, "502") ||
		strings.Contains(msg, "503") || strings.Contains(msg, "529") {
		return true
	}
	// Network errors
	if strings.Contains(msg, "timeout") || strings.Contains(msg, "connection") ||
		strings.Contains(msg, "EOF") || strings.Contains(msg, "reset") {
		return true
	}
	return false
}

// withRetry wraps an AI call with exponential-backoff retry for transient errors.
// Backoff sequence: 5 s → 15 s → 45 s.
func withRetry(ctx context.Context, provider string, fn func() (AIResponse, error)) (AIResponse, error) {
	var lastErr error
	backoff := initialBackoff

	for attempt := 0; attempt <= maxRetries; attempt++ {
		if attempt > 0 {
			log.Printf("[ai/%s] retry %d/%d after error: %v (backoff %v)", provider, attempt, maxRetries, lastErr, backoff)
			select {
			case <-ctx.Done():
				return AIResponse{}, fmt.Errorf("%s retry cancelled: %w", provider, ctx.Err())
			case <-time.After(backoff):
			}
			backoff *= 3
		}

		resp, err := fn()
		if err == nil {
			return resp, nil
		}
		lastErr = err
		if !retryableError(err) {
			return AIResponse{}, err
		}
	}

	return AIResponse{}, fmt.Errorf("%s failed after %d retries: %w", provider, maxRetries, lastErr)
}

// NewHTTPClientWithTimeout returns an HTTP client with a 2-minute timeout.
func NewHTTPClientWithTimeout() *http.Client {
	return &http.Client{Timeout: 2 * time.Minute}
}
