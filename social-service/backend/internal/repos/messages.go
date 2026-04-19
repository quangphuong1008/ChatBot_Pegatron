package repos

import (
	"context"
	"database/sql"
	"time"

	"github.com/google/uuid"

	"social-service/internal/models"
)

func InsertMessage(ctx context.Context, db *sql.DB, convID, role, msgType, content, mediaURL string) error {
	_, err := db.ExecContext(ctx,
		`INSERT INTO messages (id, conversation_id, role, type, content, media_url, sent_at)
		 VALUES (?, ?, ?, ?, ?, ?, ?)`,
		uuid.NewString(), convID, role, msgType, content, mediaURL, time.Now(),
	)
	return err
}

func ListMessages(ctx context.Context, db *sql.DB, convID string, limit, offset int) ([]*models.Message, error) {
	rows, err := db.QueryContext(ctx,
		`SELECT id, conversation_id, role, type, content, COALESCE(media_url,''), sent_at
		 FROM messages WHERE conversation_id = ?
		 ORDER BY sent_at ASC LIMIT ? OFFSET ?`,
		convID, limit, offset,
	)
	if err != nil {
		return nil, err
	}
	defer rows.Close()

	var list []*models.Message
	for rows.Next() {
		var m models.Message
		if err := rows.Scan(&m.ID, &m.ConversationID, &m.Role, &m.Type, &m.Content, &m.MediaURL, &m.SentAt); err != nil {
			return nil, err
		}
		list = append(list, &m)
	}
	return list, rows.Err()
}
