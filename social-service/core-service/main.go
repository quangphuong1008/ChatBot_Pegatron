package main

import (
	"crypto/rand"
	"database/sql"
	"encoding/hex"
	"encoding/json"
	"errors"
	"fmt"
	"log"
	"net/http"
	"net/url"
	"os"
	"strconv"
	"strings"
	"time"

	"github.com/go-chi/chi/v5"
	chiMiddleware "github.com/go-chi/chi/v5/middleware"
	"github.com/go-chi/cors"
	_ "github.com/lib/pq"
	"github.com/joho/godotenv"
)

type Config struct {
	Port             string
	PostgresDSN      string
	CORSOrigins      string
	DefaultReturnURL string
	DefaultUserEmail string
	DefaultUserName  string
	TicketTTLSeconds int
}

type User struct {
	ID    int64  `json:"id"`
	Email string `json:"email"`
	Name  string `json:"name"`
}

type issueRequest struct {
	Email      string `json:"email"`
	Name       string `json:"name"`
	TTLSeconds int    `json:"ttl_seconds"`
	ReturnTo   string `json:"return_to"`
}

type verifyRequest struct {
	Ticket string `json:"ticket"`
}

func main() {
	cfg := loadConfig()

	db := openDB(cfg.PostgresDSN)
	if err := runMigrations(db); err != nil {
		log.Fatalf("migrations: %v", err)
	}
	if err := seedDefaultUser(db, cfg.DefaultUserEmail, cfg.DefaultUserName); err != nil {
		log.Fatalf("seed default user: %v", err)
	}

	r := chi.NewRouter()
	r.Use(chiMiddleware.Logger)
	r.Use(chiMiddleware.Recoverer)
	r.Use(cors.Handler(cors.Options{
		AllowedOrigins:   splitCSV(cfg.CORSOrigins),
		AllowedMethods:   []string{"GET", "POST", "OPTIONS"},
		AllowedHeaders:   []string{"Accept", "Content-Type"},
		AllowCredentials: true,
	}))

	r.Get("/health", func(w http.ResponseWriter, r *http.Request) {
		writeJSON(w, http.StatusOK, map[string]any{"status": "ok"})
	})

	r.Get("/", homeHandler(cfg))
	r.Get("/sso/start", devStartHandler(db, cfg))
	r.Post("/api/auth/sso/issue", issueTicketHandler(db, cfg))
	r.Post("/api/auth/sso/verify", verifyTicketHandler(db))

	addr := ":" + cfg.Port
	log.Printf("core-service listening on %s", addr)
	log.Fatal(http.ListenAndServe(addr, r))
}

func loadConfig() Config {
	_ = godotenv.Load()

	return Config{
		Port:             getEnv("PORT", "2203"),
		PostgresDSN:      getEnv("POSTGRES_DSN", "postgres://postgres:12345678%40Abc@127.0.0.1:5432/social_service?sslmode=disable"),
		CORSOrigins:      getEnv("CORS_ORIGINS", "http://localhost:5400,http://localhost:9100"),
		DefaultReturnURL: getEnv("DEFAULT_RETURN_URL", "http://localhost:5400/auth/callback"),
		DefaultUserEmail: getEnv("DEFAULT_USER_EMAIL", "admin@local.dev"),
		DefaultUserName:  getEnv("DEFAULT_USER_NAME", "Local Admin"),
		TicketTTLSeconds: getEnvInt("SSO_TICKET_TTL_SECONDS", 180),
	}
}

func openDB(dsn string) *sql.DB {
	db, err := sql.Open("postgres", dsn)
	if err != nil {
		log.Fatalf("postgres open: %v", err)
	}
	if err := db.Ping(); err != nil {
		log.Fatalf("postgres ping: %v", err)
	}
	log.Println("postgres connected")
	return db
}

func runMigrations(db *sql.DB) error {
	sqlBytes, err := os.ReadFile("migrations/001_core_sso.sql")
	if err != nil {
		return err
	}
	stmts := strings.Split(string(sqlBytes), ";")
	for _, stmt := range stmts {
		s := strings.TrimSpace(stmt)
		if s == "" {
			continue
		}
		if _, err := db.Exec(s); err != nil {
			return err
		}
	}
	return nil
}

func seedDefaultUser(db *sql.DB, email, name string) error {
	email = strings.TrimSpace(email)
	if email == "" {
		return nil
	}
	name = strings.TrimSpace(name)
	if name == "" {
		name = "Local Admin"
	}

	now := time.Now()
	_, err := db.Exec(
		`INSERT INTO core_users (email, name, created_at, updated_at)
		 VALUES ($1, $2, $3, $4)
		 ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name, updated_at = EXCLUDED.updated_at`,
		email, name, now, now,
	)
	return err
}

func homeHandler(cfg Config) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "text/html; charset=utf-8")
		_, _ = fmt.Fprintf(w, `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Core SSO (Dev)</title>
  <style>
    body { font-family: Arial, sans-serif; margin: 32px; max-width: 560px; }
    .card { border: 1px solid #ddd; border-radius: 10px; padding: 18px; }
    input { width: 100%%; margin: 6px 0 14px; padding: 8px; box-sizing: border-box; }
    button { padding: 10px 14px; border: 0; border-radius: 8px; cursor: pointer; background: #0f172a; color: #fff; }
    p { color: #555; font-size: 14px; }
  </style>
</head>
<body>
  <h2>Core SSO Dev Login</h2>
  <p>Generate a one-time SSO ticket then redirect to social frontend callback.</p>
  <div class="card">
    <form method="GET" action="/sso/start">
      <label>Email</label>
      <input name="email" value="%s" />
      <label>Name</label>
      <input name="name" value="%s" />
      <label>Return URL</label>
      <input name="return_to" value="%s" />
      <button type="submit">Login With SSO Ticket</button>
    </form>
  </div>
</body>
</html>`, cfg.DefaultUserEmail, cfg.DefaultUserName, cfg.DefaultReturnURL)
	}
}

func devStartHandler(db *sql.DB, cfg Config) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		email := strings.TrimSpace(r.URL.Query().Get("email"))
		if email == "" {
			email = cfg.DefaultUserEmail
		}
		name := strings.TrimSpace(r.URL.Query().Get("name"))
		if name == "" {
			name = cfg.DefaultUserName
		}
		returnTo := strings.TrimSpace(r.URL.Query().Get("return_to"))
		if returnTo == "" {
			returnTo = cfg.DefaultReturnURL
		}

		ticket, _, _, err := issueTicket(db, email, name, cfg.TicketTTLSeconds)
		if err != nil {
			writeError(w, http.StatusInternalServerError, "cannot issue ticket")
			return
		}
		http.Redirect(w, r, appendTicket(returnTo, ticket), http.StatusFound)
	}
}

func issueTicketHandler(db *sql.DB, cfg Config) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var req issueRequest
		if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
			writeError(w, http.StatusBadRequest, "invalid json body")
			return
		}

		email := strings.TrimSpace(req.Email)
		if email == "" {
			writeError(w, http.StatusBadRequest, "email required")
			return
		}
		name := strings.TrimSpace(req.Name)
		if name == "" {
			name = cfg.DefaultUserName
		}
		ttl := req.TTLSeconds
		if ttl <= 0 {
			ttl = cfg.TicketTTLSeconds
		}

		ticket, expiresAt, user, err := issueTicket(db, email, name, ttl)
		if err != nil {
			writeError(w, http.StatusInternalServerError, "cannot issue ticket")
			return
		}

		redirectTo := ""
		if strings.TrimSpace(req.ReturnTo) != "" {
			redirectTo = appendTicket(req.ReturnTo, ticket)
		}

		writeJSON(w, http.StatusOK, map[string]any{
			"ticket":      ticket,
			"expires_at":  expiresAt.Format(time.RFC3339),
			"user":        user,
			"redirect_to": redirectTo,
		})
	}
}

func verifyTicketHandler(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		var req verifyRequest
		if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
			writeError(w, http.StatusBadRequest, "invalid json body")
			return
		}
		req.Ticket = strings.TrimSpace(req.Ticket)
		if req.Ticket == "" {
			writeError(w, http.StatusBadRequest, "ticket required")
			return
		}

		user, err := consumeTicket(db, req.Ticket)
		if err != nil {
			switch err.Error() {
			case "ticket not found", "ticket used", "ticket expired":
				writeError(w, http.StatusUnauthorized, err.Error())
			default:
				writeError(w, http.StatusInternalServerError, "verify ticket failed")
			}
			return
		}

		writeJSON(w, http.StatusOK, map[string]any{"user": user})
	}
}

func issueTicket(db *sql.DB, email, name string, ttlSeconds int) (string, time.Time, User, error) {
	now := time.Now()
	expiresAt := now.Add(time.Duration(ttlSeconds) * time.Second)

	tx, err := db.Begin()
	if err != nil {
		return "", time.Time{}, User{}, err
	}
	defer tx.Rollback()

	_, err = tx.Exec(
		`INSERT INTO core_users (email, name, created_at, updated_at)
		 VALUES ($1, $2, $3, $4)
		 ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name, updated_at = EXCLUDED.updated_at`,
		email, name, now, now,
	)
	if err != nil {
		return "", time.Time{}, User{}, err
	}

	var user User
	if err := tx.QueryRow(`SELECT id, email, name FROM core_users WHERE email = $1`, email).
		Scan(&user.ID, &user.Email, &user.Name); err != nil {
		return "", time.Time{}, User{}, err
	}

	ticket, err := randomHex(32)
	if err != nil {
		return "", time.Time{}, User{}, err
	}

	_, err = tx.Exec(
		`INSERT INTO core_sso_tickets (ticket, user_id, expires_at, used_at, created_at)
		 VALUES ($1, $2, $3, NULL, $4)`,
		ticket, user.ID, expiresAt, now,
	)
	if err != nil {
		return "", time.Time{}, User{}, err
	}

	if err := tx.Commit(); err != nil {
		return "", time.Time{}, User{}, err
	}
	return ticket, expiresAt, user, nil
}

func consumeTicket(db *sql.DB, ticket string) (User, error) {
	tx, err := db.Begin()
	if err != nil {
		return User{}, err
	}
	defer tx.Rollback()

	var (
		user      User
		expiresAt time.Time
		usedAt    sql.NullTime
	)

	err = tx.QueryRow(
		`SELECT u.id, u.email, u.name, t.expires_at, t.used_at
		 FROM core_sso_tickets t
		 JOIN core_users u ON u.id = t.user_id
		 WHERE t.ticket = $1
		 FOR UPDATE`,
		ticket,
	).Scan(&user.ID, &user.Email, &user.Name, &expiresAt, &usedAt)

	if errors.Is(err, sql.ErrNoRows) {
		return User{}, errors.New("ticket not found")
	}
	if err != nil {
		return User{}, err
	}

	if usedAt.Valid {
		return User{}, errors.New("ticket used")
	}
	if time.Now().After(expiresAt) {
		return User{}, errors.New("ticket expired")
	}

	if _, err := tx.Exec(`UPDATE core_sso_tickets SET used_at = $1 WHERE ticket = $2`, time.Now(), ticket); err != nil {
		return User{}, err
	}
	if err := tx.Commit(); err != nil {
		return User{}, err
	}
	return user, nil
}

func appendTicket(returnTo, ticket string) string {
	u, err := url.Parse(returnTo)
	if err != nil {
		return returnTo
	}
	q := u.Query()
	q.Set("ticket", ticket)
	u.RawQuery = q.Encode()
	return u.String()
}

func randomHex(n int) (string, error) {
	b := make([]byte, n)
	if _, err := rand.Read(b); err != nil {
		return "", err
	}
	return hex.EncodeToString(b), nil
}

func writeJSON(w http.ResponseWriter, status int, payload any) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(payload)
}

func writeError(w http.ResponseWriter, status int, message string) {
	writeJSON(w, status, map[string]string{"error": message})
}

func getEnv(key, fallback string) string {
	v := strings.TrimSpace(os.Getenv(key))
	if v == "" {
		return fallback
	}
	return v
}

func getEnvInt(key string, fallback int) int {
	raw := strings.TrimSpace(os.Getenv(key))
	if raw == "" {
		return fallback
	}
	n, err := strconv.Atoi(raw)
	if err != nil {
		return fallback
	}
	return n
}

func splitCSV(raw string) []string {
	parts := strings.Split(raw, ",")
	out := make([]string, 0, len(parts))
	for _, part := range parts {
		p := strings.TrimSpace(part)
		if p != "" {
			out = append(out, p)
		}
	}
	if len(out) == 0 {
		return []string{"http://localhost:5400"}
	}
	return out
}
