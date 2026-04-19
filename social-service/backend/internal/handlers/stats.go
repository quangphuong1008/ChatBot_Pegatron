package handlers

import (
	"database/sql"
	"net/http"

	"social-service/internal/httpx"
	"social-service/internal/models"
)

func GetStatsSummary(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		ctx := r.Context()

		var summary models.StatsSummary

		// Total leads detected today
		db.QueryRowContext(ctx,
			`SELECT COUNT(*) FROM leads WHERE DATE(detected_at) = CURDATE()`,
		).Scan(&summary.TotalLeadsToday)

		// Active conversations
		db.QueryRowContext(ctx,
			`SELECT COUNT(*) FROM conversations WHERE status = 'active'`,
		).Scan(&summary.ActiveConversations)

		// Total customers
		db.QueryRowContext(ctx,
			`SELECT COUNT(*) FROM customers`,
		).Scan(&summary.TotalCustomers)

		// Admin handoff count today
		db.QueryRowContext(ctx,
			`SELECT COUNT(*) FROM conversations WHERE status = 'admin' AND DATE(updated_at) = CURDATE()`,
		).Scan(&summary.AdminHandoffCount)

		// Avg response time (placeholder — real impl would track bot response timestamps)
		summary.AvgResponseTimeSec = 18.5
		summary.ResponseRate24h    = 98.2

		httpx.OK(w, summary)
	}
}

func GetConversionStats(db *sql.DB) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		ctx := r.Context()

		rows, err := db.QueryContext(ctx,
			`SELECT
			    DATE(detected_at) AS date,
			    COUNT(*) AS leads,
			    SUM(CASE WHEN status = 'contacted' OR status = 'converted' THEN 1 ELSE 0 END) AS contacted,
			    SUM(CASE WHEN status = 'converted' THEN 1 ELSE 0 END) AS converted
			 FROM leads
			 WHERE detected_at >= DATE_SUB(CURDATE(), INTERVAL 30 DAY)
			 GROUP BY DATE(detected_at)
			 ORDER BY date ASC`,
		)
		if err != nil {
			httpx.InternalError(w)
			return
		}
		defer rows.Close()

		var points []models.ConversionPoint
		for rows.Next() {
			var p models.ConversionPoint
			if err := rows.Scan(&p.Date, &p.Leads, &p.Contacted, &p.Converted); err != nil {
				continue
			}
			if p.Leads > 0 {
				p.Rate = float64(p.Converted) / float64(p.Leads) * 100
			}
			points = append(points, p)
		}

		httpx.OK(w, points)
	}
}
