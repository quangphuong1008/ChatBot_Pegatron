# core-service (port 2203)

Minimal SSO core for local development.

Database: PostgreSQL via `POSTGRES_DSN`.

## Run

```powershell
cd C:\Users\Admin\Downloads\social-service\core-service
copy .env.example .env
go mod tidy
go run main.go
```

## Endpoints

- `GET /health`
- `POST /api/auth/sso/verify` body: `{ "ticket": "..." }`
- `POST /api/auth/sso/issue` body: `{ "email": "...", "name": "...", "ttl_seconds": 180, "return_to": "http://localhost:5400/auth/callback" }`
- `GET /` simple dev login UI that issues a ticket and redirects to frontend callback
