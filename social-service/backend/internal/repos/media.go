package repos

import (
	"context"
	"database/sql"
	"encoding/json"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

func ListMedia(ctx context.Context, db *sql.DB, fanpageID, category string) ([]*models.MediaItem, error) {
	args := []any{}
	where := "WHERE 1=1"
	if fanpageID != "" {
		where += " AND fanpage_id = ?"
		args = append(args, fanpageID)
	}
	if category != "" {
		where += " AND category = ?"
		args = append(args, category)
	}

	rows, err := db.QueryContext(ctx,
		`SELECT id, fanpage_id, name, category, url, mime_type, COALESCE(tags, '[]'), created_at
		 FROM media_library `+where+` ORDER BY created_at DESC`,
		args...,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.MediaItem
	for rows.Next() {
		var m models.MediaItem
		var tagsJSON string
		if err := rows.Scan(&m.ID, &m.FanpageID, &m.Name, &m.Category, &m.URL, &m.MimeType, &tagsJSON, &m.CreatedAt); err != nil {
			return nil, err
		}
		_ = json.Unmarshal([]byte(tagsJSON), &m.Tags)
		list = append(list, &m)
	}
	return list, rows.Err()
}

func GetMedia(ctx context.Context, db *sql.DB, id string) (*models.MediaItem, error) {
	var m models.MediaItem
	var tagsJSON string
	err := db.QueryRowContext(ctx,
		`SELECT id, fanpage_id, name, category, url, mime_type, COALESCE(tags, '[]'), created_at
		 FROM media_library WHERE id = ?`, id,
	).Scan(&m.ID, &m.FanpageID, &m.Name, &m.Category, &m.URL, &m.MimeType, &tagsJSON, &m.CreatedAt)
	if err == sql.ErrNoRows {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}
	_ = json.Unmarshal([]byte(tagsJSON), &m.Tags)
	return &m, nil
}

func CreateMedia(ctx context.Context, db *sql.DB, m *models.MediaItem) (*models.MediaItem, error) {
	m.ID = uuid.NewString()
	m.CreatedAt = time.Now()
	if m.Tags == nil {
		m.Tags = []string{}
	}

	tagsJSON, _ := json.Marshal(m.Tags)
	_, err := db.ExecContext(ctx,
		`INSERT INTO media_library (id, fanpage_id, name, category, url, mime_type, tags, created_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
		m.ID, m.FanpageID, m.Name, m.Category, m.URL, m.MimeType, string(tagsJSON), m.CreatedAt,
	)
	return m, err
}

func UpdateMedia(ctx context.Context, db *sql.DB, id, name, category, url, mimeType string, tags []string) error {
	if tags == nil {
		tags = []string{}
	}
	tagsJSON, _ := json.Marshal(tags)
	_, err := db.ExecContext(ctx,
		`UPDATE media_library SET name=?, category=?, url=?, mime_type=?, tags=? WHERE id=?`,
		name, category, url, mimeType, string(tagsJSON), id,
	)
	return err
}

func DeleteMedia(ctx context.Context, db *sql.DB, id string) error {
	_, err := db.ExecContext(ctx, `DELETE FROM media_library WHERE id = ?`, id)
	return err
}
