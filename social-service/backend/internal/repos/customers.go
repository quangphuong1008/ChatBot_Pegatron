package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

// UpsertCustomer creates or returns existing customer by (fanpageID, senderID).
// senderID is PSID for Messenger or ZaloID for Zalo.
func UpsertCustomer(ctx context.Context, db *sql.DB, fanpageID, senderID string, channel models.Channel) (*models.Customer, error) {
	var c models.Customer

	col := "psid"
	if channel == models.ChannelZalo {
		col = "zalo_id"
	}

	query := `SELECT id, psid, zalo_id, fanpage_id, name, phone, avatar_url,
	                 funnel_stage, lead_score, notes, last_seen_at, created_at
	          FROM customers WHERE fanpage_id = ? AND ` + col + ` = ? LIMIT 1`

	err := db.QueryRowContext(ctx, query, fanpageID, senderID).Scan(
		&c.ID, &c.PSID, &c.ZaloID, &c.FanpageID,
		&c.Name, &c.Phone, &c.AvatarURL,
		&c.FunnelStage, &c.LeadScore, &c.Notes,
		&c.LastSeenAt, &c.CreatedAt,
	)
	if err == nil {
		// Update last_seen_at
		_, _ = db.ExecContext(ctx, `UPDATE customers SET last_seen_at = ? WHERE id = ?`, time.Now(), c.ID)
		return &c, nil
	}
	if err != sql.ErrNoRows {
		return nil, err
	}

	// Create new customer
	id := uuid.NewString()
	now := time.Now()
	psid, zaloID := "", ""
	if channel == models.ChannelMessenger {
		psid = senderID
	} else {
		zaloID = senderID
	}

	_, err = db.ExecContext(ctx,
		`INSERT INTO customers (id, psid, zalo_id, fanpage_id, name, phone, avatar_url,
		                        funnel_stage, lead_score, notes, last_seen_at, created_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
		id, psid, zaloID, fanpageID, senderID, "", "", models.StageCold, 0, "", now, now,
	)
	if err != nil {
		return nil, err
	}

	return &models.Customer{
		ID: id, PSID: psid, ZaloID: zaloID, FanpageID: fanpageID,
		Name: senderID, FunnelStage: models.StageCold, LeadScore: 0,
		LastSeenAt: now, CreatedAt: now,
	}, nil
}

func GetCustomer(ctx context.Context, db *sql.DB, id string) (*models.Customer, error) {
	var c models.Customer
	err := db.QueryRowContext(ctx,
		`SELECT id, psid, zalo_id, fanpage_id, name, phone, avatar_url,
		        funnel_stage, lead_score, notes, last_seen_at, created_at
		 FROM customers WHERE id = ?`, id,
	).Scan(
		&c.ID, &c.PSID, &c.ZaloID, &c.FanpageID,
		&c.Name, &c.Phone, &c.AvatarURL,
		&c.FunnelStage, &c.LeadScore, &c.Notes,
		&c.LastSeenAt, &c.CreatedAt,
	)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return &c, err
}

func ListCustomers(ctx context.Context, db *sql.DB, fanpageID, stage, search string, limit, offset int) ([]*models.Customer, error) {
	args := []any{}
	where := "WHERE 1=1"
	if fanpageID != "" {
		where += " AND fanpage_id = ?"
		args = append(args, fanpageID)
	}
	if stage != "" {
		where += " AND funnel_stage = ?"
		args = append(args, stage)
	}
	if search != "" {
		where += " AND (name LIKE ? OR phone LIKE ?)"
		like := "%" + search + "%"
		args = append(args, like, like)
	}
	args = append(args, limit, offset)

	rows, err := db.QueryContext(ctx,
		`SELECT id, psid, zalo_id, fanpage_id, name, phone, avatar_url,
		        funnel_stage, lead_score, notes, last_seen_at, created_at
		 FROM customers `+where+` ORDER BY last_seen_at DESC LIMIT ? OFFSET ?`, args...,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.Customer
	for rows.Next() {
		var c models.Customer
		if err := rows.Scan(
			&c.ID, &c.PSID, &c.ZaloID, &c.FanpageID,
			&c.Name, &c.Phone, &c.AvatarURL,
			&c.FunnelStage, &c.LeadScore, &c.Notes,
			&c.LastSeenAt, &c.CreatedAt,
		); err != nil {
			return nil, err
		}
		list = append(list, &c)
	}
	return list, rows.Err()
}

func UpdateCustomer(ctx context.Context, db *sql.DB, id, name, phone, stage, notes string, leadScore int) error {
	_, err := db.ExecContext(ctx,
		`UPDATE customers SET name=?, phone=?, funnel_stage=?, notes=?, lead_score=? WHERE id=?`,
		name, phone, stage, notes, leadScore, id,
	)
	return err
}
