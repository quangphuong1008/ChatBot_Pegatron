package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

func UpsertLead(ctx context.Context, db *sql.DB, customerID, fanpageID, convID, phone string) error {
	var id string
	err := db.QueryRowContext(ctx, `SELECT id FROM leads WHERE customer_id = ?`, customerID).Scan(&id)
	if err == nil {
		// Update phone + status if it changed
		_, err = db.ExecContext(ctx,
			`UPDATE leads SET phone=?, status=?, updated_at=? WHERE id=?`,
			phone, models.LeadPending, time.Now(), id,
		)
		return err
	}
	if err != sql.ErrNoRows {
		return err
	}

	_, err = db.ExecContext(ctx,
		`INSERT INTO leads (id, customer_id, fanpage_id, conversation_id, phone, status, note, detected_at, updated_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)`,
		uuid.NewString(), customerID, fanpageID, convID, phone, models.LeadPending, "", time.Now(), time.Now(),
	)
	return err
}

func ListLeads(ctx context.Context, db *sql.DB, status, fanpageID string, limit, offset int) ([]*models.Lead, error) {
	args := []any{}
	where := "WHERE 1=1"
	if status != "" {
		where += " AND l.status = ?"
		args = append(args, status)
	}
	if fanpageID != "" {
		where += " AND l.fanpage_id = ?"
		args = append(args, fanpageID)
	}
	args = append(args, limit, offset)

	rows, err := db.QueryContext(ctx,
		`SELECT l.id, l.customer_id, COALESCE(c.name, ''), l.fanpage_id, COALESCE(f.name,''),
		        COALESCE(c.funnel_stage,''), l.status, l.note, l.conversation_id, l.phone, l.detected_at, l.updated_at
		 FROM leads l
		 LEFT JOIN customers c ON c.id = l.customer_id
		 LEFT JOIN fanpages f ON f.id = l.fanpage_id
		 `+where+` ORDER BY l.detected_at DESC LIMIT ? OFFSET ?`, args...,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.Lead
	for rows.Next() {
		var l models.Lead
		if err := rows.Scan(&l.ID, &l.CustomerID, &l.CustomerName, &l.FanpageID, &l.FanpageName,
			&l.FunnelStage, &l.Status, &l.Note, &l.ConversationID, &l.Phone, &l.DetectedAt, &l.UpdatedAt); err != nil {
			return nil, err
		}
		list = append(list, &l)
	}
	return list, rows.Err()
}

func UpdateLeadStatus(ctx context.Context, db *sql.DB, id, status, note string) error {
	_, err := db.ExecContext(ctx,
		`UPDATE leads SET status=?, note=?, updated_at=? WHERE id=?`,
		status, note, time.Now(), id,
	)
	return err
}
