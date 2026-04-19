package repos

import (
	"context"
	"database/sql"
	"encoding/json"
	"time"

	"github.com/google/uuid"
)

type IDCardInfo struct {
	FullName         string
	IDCardNumber     string
	PermanentAddress string
	CurrentAddress   string
	IssueDate        string
	DateOfBirth      string
	Gender           string
	Confidence       float64
	Raw              map[string]any
}

func EnsureCandidateProfile(
	ctx context.Context,
	db *sql.DB,
	customerID, fanpageID, channel, externalUserID, facebookName string,
) error {
	now := time.Now()

	_, err := db.ExecContext(ctx,
		`INSERT INTO candidate_profiles (
		    id, customer_id, fanpage_id, channel, external_user_id, captured_date,
		    facebook_name, full_name, created_at, updated_at
		) VALUES (?, ?, ?, ?, ?, CURDATE(), ?, ?, ?, ?)
		ON DUPLICATE KEY UPDATE
		    fanpage_id = VALUES(fanpage_id),
		    channel = VALUES(channel),
		    external_user_id = VALUES(external_user_id),
		    facebook_name = VALUES(facebook_name),
		    updated_at = VALUES(updated_at)`,
		uuid.NewString(), customerID, fanpageID, channel, externalUserID,
		facebookName, facebookName, now, now,
	)
	return err
}

func UpdateCandidatePhone(ctx context.Context, db *sql.DB, customerID, phone string) error {
	_, err := db.ExecContext(ctx,
		`UPDATE candidate_profiles
		 SET contact_phone = ?, phone_detected = 1, updated_at = ?
		 WHERE customer_id = ?`,
		phone, time.Now(), customerID,
	)
	return err
}

func UpdateCandidateIDCard(ctx context.Context, db *sql.DB, customerID, imageURL string, info IDCardInfo) error {
	rawJSON, _ := json.Marshal(info.Raw)

	_, err := db.ExecContext(ctx,
		`UPDATE candidate_profiles
		 SET id_card_verified = 1,
		     id_card_confidence = ?,
		     id_card_number = ?,
		     full_name = CASE WHEN full_name = '' THEN ? ELSE full_name END,
		     permanent_address = CASE WHEN permanent_address = '' THEN ? ELSE permanent_address END,
		     current_address = CASE WHEN current_address = '' THEN ? ELSE current_address END,
		     gender = CASE WHEN gender = '' THEN ? ELSE gender END,
		     id_card_issue_date = CASE WHEN ? = '' THEN id_card_issue_date ELSE STR_TO_DATE(?, '%Y-%m-%d') END,
		     date_of_birth = CASE WHEN ? = '' THEN date_of_birth ELSE STR_TO_DATE(?, '%Y-%m-%d') END,
		     zalo_id_card_image_url = ?,
		     id_card_extracted_json = ?,
		     updated_at = ?
		 WHERE customer_id = ?`,
		info.Confidence,
		info.IDCardNumber,
		info.FullName,
		info.PermanentAddress,
		info.CurrentAddress,
		info.Gender,
		info.IssueDate, info.IssueDate,
		info.DateOfBirth, info.DateOfBirth,
		imageURL,
		string(rawJSON),
		time.Now(),
		customerID,
	)
	return err
}

func UpdateCustomerPhone(ctx context.Context, db *sql.DB, customerID, phone string) error {
	_, err := db.ExecContext(ctx,
		`UPDATE customers
		 SET phone = CASE WHEN phone = '' THEN ? ELSE phone END,
		     last_seen_at = ?
		 WHERE id = ?`,
		phone, time.Now(), customerID,
	)
	return err
}
