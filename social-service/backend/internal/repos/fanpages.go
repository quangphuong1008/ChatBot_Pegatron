package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

func ListFanpages(ctx context.Context, db *sql.DB) ([]*models.Fanpage, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, name, channel, page_id, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at
		 FROM fanpages ORDER BY created_at DESC`,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.Fanpage
	for rows.Next() {
		var f models.Fanpage
		if err := rows.Scan(&f.ID, &f.Name, &f.Channel, &f.PageID,
			&f.BotEnabled, &f.HandoffMinutes, &f.ZaloNotifyPhone,
			&f.CreatedAt, &f.UpdatedAt); err != nil {
			return nil, err
		}
		list = append(list, &f)
	}
	return list, rows.Err()
}

// GetFanpageByPageID looks up a fanpage by its external channel page ID
// (Facebook page_id or Zalo OA ID), not the internal UUID.
func GetFanpageByPageID(ctx context.Context, db *sql.DB, pageID string) (*models.Fanpage, error) {
	var f models.Fanpage
	err := db.QueryRowContext(ctx,
		`SELECT id, name, channel, page_id, access_token, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at
		 FROM fanpages WHERE page_id = ? LIMIT 1`, pageID,
	).Scan(&f.ID, &f.Name, &f.Channel, &f.PageID, &f.AccessToken,
		&f.BotEnabled, &f.HandoffMinutes, &f.ZaloNotifyPhone,
		&f.CreatedAt, &f.UpdatedAt)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return &f, err
}

func GetFanpage(ctx context.Context, db *sql.DB, id string) (*models.Fanpage, error) {
	var f models.Fanpage
	err := db.QueryRowContext(ctx,
		`SELECT id, name, channel, page_id, access_token, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at
		 FROM fanpages WHERE id = ?`, id,
	).Scan(&f.ID, &f.Name, &f.Channel, &f.PageID, &f.AccessToken,
		&f.BotEnabled, &f.HandoffMinutes, &f.ZaloNotifyPhone,
		&f.CreatedAt, &f.UpdatedAt)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	return &f, err
}

func CreateFanpage(ctx context.Context, db *sql.DB, f *models.Fanpage) (*models.Fanpage, error) {
	f.ID = uuid.NewString()
	now := time.Now()
	f.CreatedAt = now
	f.UpdatedAt = now
	if f.HandoffMinutes == 0 {
		f.HandoffMinutes = 30
	}

	_, err := db.ExecContext(ctx,
		`INSERT INTO fanpages (id, name, channel, page_id, access_token, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
		f.ID, f.Name, f.Channel, f.PageID, f.AccessToken,
		f.BotEnabled, f.HandoffMinutes, f.ZaloNotifyPhone, now, now,
	)
	return f, err
}

func UpdateFanpage(ctx context.Context, db *sql.DB, f *models.Fanpage) error {
	f.UpdatedAt = time.Now()
	_, err := db.ExecContext(ctx,
		`UPDATE fanpages SET name=?, access_token=?, bot_enabled=?, handoff_minutes=?, zalo_notify_phone=?, updated_at=?
		 WHERE id=?`,
		f.Name, f.AccessToken, f.BotEnabled, f.HandoffMinutes, f.ZaloNotifyPhone, f.UpdatedAt, f.ID,
	)
	return err
}

func DeleteFanpage(ctx context.Context, db *sql.DB, id string) error {
	_, err := db.ExecContext(ctx, `DELETE FROM fanpages WHERE id = ?`, id)
	return err
}
