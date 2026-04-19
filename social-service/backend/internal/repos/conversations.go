package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

// UpsertConversation returns active conversation for customer, creating one if needed.
func UpsertConversation(ctx context.Context, db *sql.DB, customerID, fanpageID string, channel models.Channel) (*models.Conversation, error) {
	var c models.Conversation
	err := db.QueryRowContext(ctx,
		`SELECT id, customer_id, fanpage_id, channel, status, admin_active, started_at, updated_at
		 FROM conversations
		 WHERE customer_id = ? AND status != 'closed'
		 ORDER BY updated_at DESC LIMIT 1`,
		customerID,
	).Scan(&c.ID, &c.CustomerID, &c.FanpageID, &c.Channel, &c.Status, &c.AdminActive, &c.StartedAt, &c.UpdatedAt)

	if err == nil {
		// bump updated_at
		_, _ = db.ExecContext(ctx, `UPDATE conversations SET updated_at = ? WHERE id = ?`, time.Now(), c.ID)
		return &c, nil
	}
	if err != sql.ErrNoRows {
		return nil, err
	}

	// Create new conversation
	id := uuid.NewString()
	now := time.Now()
	_, err = db.ExecContext(ctx,
		`INSERT INTO conversations (id, customer_id, fanpage_id, channel, status, admin_active, started_at, updated_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
		id, customerID, fanpageID, channel, models.ConvStatusActive, false, now, now,
	)
	if err != nil {
		return nil, err
	}

	return &models.Conversation{
		ID: id, CustomerID: customerID, FanpageID: fanpageID,
		Channel: channel, Status: models.ConvStatusActive,
		StartedAt: now, UpdatedAt: now,
	}, nil
}

func GetConversation(ctx context.Context, db *sql.DB, id string) (*models.Conversation, error) {
	var c models.Conversation
	err := db.QueryRowContext(ctx,
		`SELECT id, customer_id, fanpage_id, channel, status, admin_active, started_at, updated_at
		 FROM conversations WHERE id = ?`, id,
	).Scan(&c.ID, &c.CustomerID, &c.FanpageID, &c.Channel, &c.Status, &c.AdminActive, &c.StartedAt, &c.UpdatedAt)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return &c, err
}

func ListConversations(ctx context.Context, db *sql.DB, fanpageID, status string, limit, offset int) ([]*models.Conversation, error) {
	args := []any{}
	where := "WHERE 1=1"
	if fanpageID != "" {
		where += " AND c.fanpage_id = ?"
		args = append(args, fanpageID)
	}
	if status != "" {
		where += " AND c.status = ?"
		args = append(args, status)
	}
	args = append(args, limit, offset)

	rows, err := db.QueryContext(ctx,
		`SELECT c.id, c.customer_id, COALESCE(cu.name,'') AS customer_name,
		        c.fanpage_id, c.channel, c.status, c.admin_active, c.started_at, c.updated_at
		 FROM conversations c
		 LEFT JOIN customers cu ON cu.id = c.customer_id
		 `+where+` ORDER BY c.updated_at DESC LIMIT ? OFFSET ?`, args...,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.Conversation
	for rows.Next() {
		var c models.Conversation
		if err := rows.Scan(&c.ID, &c.CustomerID, &c.CustomerName, &c.FanpageID, &c.Channel, &c.Status, &c.AdminActive, &c.StartedAt, &c.UpdatedAt); err != nil {
			return nil, err
		}
		list = append(list, &c)
	}
	return list, rows.Err()
}

func SetConversationStatus(ctx context.Context, db *sql.DB, id, status string, adminActive bool) error {
	_, err := db.ExecContext(ctx,
		`UPDATE conversations SET status = ?, admin_active = ?, updated_at = ? WHERE id = ?`,
		status, adminActive, time.Now(), id,
	)
	return err
}
