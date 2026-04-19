package main

import (
	"context"
	"fmt"
	"log"
	"net/http"
	"strings"

	"github.com/go-chi/chi/v5"
	chiMiddleware "github.com/go-chi/chi/v5/middleware"
	"github.com/go-chi/cors"

	"social-service/internal/config"
	"social-service/internal/handlers"
	mw "social-service/internal/middleware"
	"social-service/internal/quality"
	"social-service/internal/repos"
	"social-service/internal/storage"
)

func main() {
	cfg := config.Load()

	db    := storage.NewMySQL(cfg.MYSQLDSN)
	// redis := storage.NewRedis(cfg.RedisAddr, cfg.RedisPwd)

	// ── Quality engine ────────────────────────────────────────────────────────
	_ = repos.MarkStuckRunsFailed(context.Background(), db) // heal any stuck runs from previous crash

	qualityAnalyzer  := quality.NewAnalyzer(db)
	qualityScheduler, err := quality.NewScheduler(db, qualityAnalyzer)
	if err != nil {
		log.Fatalf("quality scheduler init: %v", err)
	}
	if err := qualityScheduler.Start(context.Background()); err != nil {
		log.Printf("[quality] scheduler start warning: %v", err)
	}
	defer qualityScheduler.Stop()

	authHandler := &handlers.AuthHandler{
		JWTSecret:  cfg.JWTSecret,
		CoreAPIURL: cfg.CoreAPIURL,
	}

	webhookHandler := &handlers.WebhookHandler{
		FBVerifyToken:   cfg.FBVerifyToken,
		FBAppSecret:     cfg.FBAppSecret,
		ZaloVerifyToken: cfg.ZaloVerifyToken,
		ZaloAppSecret:   cfg.ZaloAppSecret,
		AIServiceURL:    cfg.AIServiceURL,
		DB:              db,
		// Redis:           redis,
	}

	r := chi.NewRouter()
	r.Use(chiMiddleware.Logger)
	r.Use(chiMiddleware.Recoverer)
	r.Use(cors.Handler(cors.Options{
		AllowedOrigins:   strings.Split(cfg.CORSOrigins, ","),
		AllowedMethods:   []string{"GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"},
		AllowedHeaders:   []string{"Accept", "Authorization", "Content-Type"},
		AllowCredentials: true,
	}))

	// ── Health ────────────────────────────────────────────────────────────────
	r.Get("/health", func(w http.ResponseWriter, r *http.Request) {
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write([]byte(`{"status":"ok"}`))
	})

	// ── Auth (public) ─────────────────────────────────────────────────────────
	r.Route("/api/auth", func(r chi.Router) {
		r.Post("/sso", authHandler.SSOLogin)
	})

	// ── Webhooks (public — verified by token/signature) ───────────────────────
	r.Route("/webhook", func(r chi.Router) {
		r.Get("/facebook", webhookHandler.FacebookVerify)
		r.Post("/facebook", webhookHandler.FacebookEvents)
		r.Get("/zalo", webhookHandler.ZaloVerify)
		r.Post("/zalo", webhookHandler.ZaloEvents)
	})

	// ── Protected API ─────────────────────────────────────────────────────────
	r.Group(func(r chi.Router) {
		r.Use(mw.RequireAuth(cfg.JWTSecret))

		// Fanpages
		r.Get("/api/fanpages", handlers.ListFanpages(db))
		r.Post("/api/fanpages", handlers.CreateFanpage(db))
		r.Get("/api/fanpages/{id}", handlers.GetFanpage(db))
		r.Put("/api/fanpages/{id}", handlers.UpdateFanpage(db))
		r.Delete("/api/fanpages/{id}", handlers.DeleteFanpage(db))

		// Customers
		r.Get("/api/customers", handlers.ListCustomers(db))
		r.Get("/api/customers/{id}", handlers.GetCustomer(db))
		r.Patch("/api/customers/{id}", handlers.UpdateCustomer(db))

		// Conversations
		r.Get("/api/conversations", handlers.ListConversations(db))
		r.Get("/api/conversations/{id}", handlers.GetConversation(db))
		r.Get("/api/conversations/{id}/messages", handlers.ListMessages(db))
		r.Post("/api/conversations/{id}/handoff", handlers.HandoffConversation(db))
		r.Post("/api/conversations/{id}/close", handlers.CloseConversation(db, qualityAnalyzer))

		// Leads
		r.Get("/api/leads", handlers.ListLeads(db))
		r.Patch("/api/leads/{id}", handlers.UpdateLead(db))

		// Media library
		r.Get("/api/media", handlers.ListMedia(db))
		r.Post("/api/media", handlers.CreateMedia(db))
		r.Get("/api/media/{id}", handlers.GetMediaItem(db))
		r.Put("/api/media/{id}", handlers.UpdateMedia(db))
		r.Delete("/api/media/{id}", handlers.DeleteMedia(db))

		// Stats
		r.Get("/api/stats/summary", handlers.GetStatsSummary(db))
		r.Get("/api/stats/conversion", handlers.GetConversionStats(db))

		// Quality
		r.Get("/api/quality/settings", handlers.GetQualitySettings(db))
		r.Put("/api/quality/settings", handlers.UpdateQualitySettings(db))

		r.Get("/api/quality/jobs", handlers.ListQualityJobs(db))
		r.Post("/api/quality/jobs", handlers.CreateQualityJob(db, qualityScheduler))
		r.Get("/api/quality/jobs/{id}", handlers.GetQualityJob(db))
		r.Put("/api/quality/jobs/{id}", handlers.UpdateQualityJob(db, qualityScheduler))
		r.Delete("/api/quality/jobs/{id}", handlers.DeleteQualityJob(db, qualityScheduler))

		r.Post("/api/quality/jobs/{id}/run", handlers.TriggerQualityJob(db, qualityScheduler))
		r.Post("/api/quality/jobs/{id}/test", handlers.TestQualityJob(db, qualityScheduler))

		r.Get("/api/quality/jobs/{id}/runs", handlers.ListQualityJobRuns(db))
		r.Get("/api/quality/runs/{runId}", handlers.GetQualityJobRun(db))
		r.Get("/api/quality/runs/{runId}/results", handlers.ListQualityResults(db))
		r.Get("/api/quality/conversations/{convId}/results", handlers.ListQualityResultsByConv(db))
	})

	// ── Internal API (for AI service callbacks) ───────────────────────────────
	r.Group(func(r chi.Router) {
		r.Use(mw.RequireAPIKey(cfg.InternalAPIKey))

		// AI logs its own reply
		r.Post("/internal/messages", handlers.LogBotMessage(db))

		// AI detected a phone number → create lead
		r.Post("/internal/leads", handlers.CreateLead(db))

		// AI enriched customer data
		r.Patch("/internal/customers", handlers.UpdateCustomerInternal(db))

		// AI fetches fanpage config before processing
		r.Get("/internal/fanpages/config", handlers.GetFanpageConfig(db))

		// AI fetches or creates customer by PSID/ZaloID
		r.Get("/internal/customers/lookup", handlers.GetCustomerByPSID(db))
	})

	addr := fmt.Sprintf(":%s", cfg.Port)
	log.Printf("social-service listening on %s", addr)
	log.Fatal(http.ListenAndServe(addr, r))
}
