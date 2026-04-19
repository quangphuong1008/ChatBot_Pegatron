package handlers

import (
	"bytes"
	"context"
	"crypto/hmac"
	"crypto/sha256"
	"database/sql"
	"encoding/hex"
	"encoding/json"
	"io"
	"log"
	"net/http"
	"regexp"
	"strings"
	"time"

	// "github.com/redis/go-redis/v9"

	"social-service/internal/httpx"
	"social-service/internal/models"
	"social-service/internal/repos"
)

var vnPhoneRegex = regexp.MustCompile(`(?i)(?:\+?84|0)(?:[0-9][\s\.\-]?){8,10}`)

type WebhookHandler struct {
	FBVerifyToken   string
	FBAppSecret     string
	ZaloVerifyToken string
	ZaloAppSecret   string
	AIServiceURL    string
	DB              *sql.DB
	// Redis           *redis.Client
}

// ── Facebook ─────────────────────────────────────────────────────────────────

// GET /webhook/facebook — Facebook verification challenge
func (h *WebhookHandler) FacebookVerify(w http.ResponseWriter, r *http.Request) {
	mode := r.URL.Query().Get("hub.mode")
	token := r.URL.Query().Get("hub.verify_token")
	challenge := r.URL.Query().Get("hub.challenge")

	if mode == "subscribe" && token == h.FBVerifyToken {
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write([]byte(challenge))
		return
	}
	httpx.Error(w, http.StatusForbidden, "invalid verify token")
}

// POST /webhook/facebook — receive message events
func (h *WebhookHandler) FacebookEvents(w http.ResponseWriter, r *http.Request) {
	// Verify X-Hub-Signature-256
	if h.FBAppSecret != "" {
		body, err := io.ReadAll(r.Body)
		if err != nil {
			httpx.BadRequest(w, "cannot read body")
			return
		}
		r.Body = io.NopCloser(bytes.NewReader(body))

		sig := r.Header.Get("X-Hub-Signature-256")
		if !verifyHMAC(body, h.FBAppSecret, sig, "sha256=") {
			httpx.Error(w, http.StatusUnauthorized, "invalid signature")
			return
		}
	}

	var payload fbPayload
	if err := json.NewDecoder(r.Body).Decode(&payload); err != nil {
		httpx.BadRequest(w, "invalid payload")
		return
	}

	// Acknowledge immediately — Facebook requires 200 within 20s
	w.WriteHeader(http.StatusOK)

	// Process asynchronously
	go h.processFacebookPayload(payload)
}

type fbPayload struct {
	Object string `json:"object"`
	Entry  []struct {
		ID        string `json:"id"` // Page ID
		Messaging []struct {
			Sender    struct{ ID string } `json:"sender"`
			Recipient struct{ ID string } `json:"recipient"`
			Timestamp int64               `json:"timestamp"`
			Message   *struct {
				Mid         string `json:"mid"`
				Text        string `json:"text"`
				Attachments []struct {
					Type    string         `json:"type"`
					Payload map[string]any `json:"payload"`
				} `json:"attachments"`
			} `json:"message"`
		} `json:"messaging"`
	} `json:"entry"`
}

func (h *WebhookHandler) processFacebookPayload(payload fbPayload) {
	if payload.Object != "page" {
		return
	}
	for _, entry := range payload.Entry {
		fanpageID := entry.ID
		for _, ev := range entry.Messaging {
			if ev.Message == nil {
				continue
			}
			psid := ev.Sender.ID
			content := ev.Message.Text
			msgType := models.TypeText

			// Detect attachment type
			if len(ev.Message.Attachments) > 0 {
				switch ev.Message.Attachments[0].Type {
				case "audio":
					msgType = models.TypeAudio
					if p, ok := ev.Message.Attachments[0].Payload["url"].(string); ok {
						content = p
					}
				case "image":
					msgType = models.TypeImage
					if p, ok := ev.Message.Attachments[0].Payload["url"].(string); ok {
						content = p
					}
				}
			}

			h.handleIncomingMessage(fanpageID, psid, models.ChannelMessenger, msgType, content)
		}
	}
}

// ── Zalo ─────────────────────────────────────────────────────────────────────

// GET /webhook/zalo
func (h *WebhookHandler) ZaloVerify(w http.ResponseWriter, r *http.Request) {
	token := r.URL.Query().Get("verifyToken")
	if token == h.ZaloVerifyToken {
		w.WriteHeader(http.StatusOK)
		_, _ = w.Write([]byte(token))
		return
	}
	httpx.Error(w, http.StatusForbidden, "invalid verify token")
}

// POST /webhook/zalo
func (h *WebhookHandler) ZaloEvents(w http.ResponseWriter, r *http.Request) {
	var payload zaloPayload
	if err := json.NewDecoder(r.Body).Decode(&payload); err != nil {
		httpx.BadRequest(w, "invalid payload")
		return
	}

	w.WriteHeader(http.StatusOK)

	go h.processZaloPayload(payload)
}

type zaloPayload struct {
	AppID     string `json:"app_id"`
	EventName string `json:"event_name"`
	Sender    struct {
		ID string `json:"id"`
	} `json:"sender"`
	Recipient struct {
		ID string `json:"id"` // OA ID
	} `json:"recipient"`
	Message struct {
		Text        string `json:"text"`
		Attachments []struct {
			Type    string         `json:"type"`
			Payload map[string]any `json:"payload"`
		} `json:"attachments"`
	} `json:"message"`
	Timestamp int64 `json:"timestamp"`
}

func (h *WebhookHandler) processZaloPayload(payload zaloPayload) {
	if payload.EventName != "user_send_text" &&
		payload.EventName != "user_send_image" &&
		payload.EventName != "user_send_audio" {
		return
	}

	zaloID := payload.Sender.ID
	oaID := payload.Recipient.ID
	content := payload.Message.Text
	msgType := models.TypeText

	if len(payload.Message.Attachments) > 0 {
		switch payload.EventName {
		case "user_send_image":
			msgType = models.TypeImage
			if p, ok := payload.Message.Attachments[0].Payload["url"].(string); ok {
				content = p
			}
		case "user_send_audio":
			msgType = models.TypeAudio
			if p, ok := payload.Message.Attachments[0].Payload["url"].(string); ok {
				content = p
			}
		}
	}

	h.handleIncomingMessage(oaID, zaloID, models.ChannelZalo, msgType, content)
}

// ── Core logic ────────────────────────────────────────────────────────────────

// handleIncomingMessage: resolve fanpage → upsert customer/conversation → log → forward to AI
//
// externalPageID is the Facebook Page ID or Zalo OA ID from the webhook payload.
// We resolve it to an internal fanpage UUID before any DB writes.
func (h *WebhookHandler) handleIncomingMessage(
	externalPageID, senderID string,
	channel models.Channel,
	msgType, content string,
) {
	ctx := context.Background()

	// Resolve external page ID → internal fanpage record
	fanpage, err := repos.GetFanpageByPageID(ctx, h.DB, externalPageID)
	if err != nil {
		log.Printf("webhook: get fanpage by page_id=%s: %v", externalPageID, err)
		return
	}
	if fanpage == nil {
		log.Printf("webhook: no fanpage registered for page_id=%s — ignoring", externalPageID)
		return
	}
	fanpageID := fanpage.ID // internal UUID from here on

	// Redis handoff check disabled.
	// handoffKey := "admin_active:" + senderID
	// isHandoff, _ := h.Redis.Exists(ctx, handoffKey).Result()
	// if isHandoff > 0 {
	// 	// Admin is active — only log, do not forward to AI
	// 	log.Printf("webhook: [%s] admin active for %s — skipping bot", channel, senderID)
	// 	h.logMessage(ctx, fanpageID, senderID, channel, msgType, content, models.RoleUser)
	// 	return
	// }

	// Upsert customer
	customer, err := repos.UpsertCustomer(ctx, h.DB, fanpageID, senderID, channel)
	if err != nil {
		log.Printf("webhook: upsert customer: %v", err)
		return
	}
	if err := repos.EnsureCandidateProfile(ctx, h.DB, customer.ID, fanpageID, channel, senderID, customer.Name); err != nil {
		log.Printf("webhook: ensure candidate profile: %v", err)
	}

	// Upsert conversation
	conv, err := repos.UpsertConversation(ctx, h.DB, customer.ID, fanpageID, channel)
	if err != nil {
		log.Printf("webhook: upsert conversation: %v", err)
		return
	}

	// Log user message
	mediaURL := ""
	if msgType == models.TypeImage || msgType == models.TypeAudio {
		mediaURL = content
	}
	if err := repos.InsertMessage(ctx, h.DB, conv.ID, models.RoleUser, msgType, content, mediaURL); err != nil {
		log.Printf("webhook: insert message: %v", err)
	}

	// Detect phone in incoming text and persist.
	if msgType == models.TypeText {
		if phone := extractPhoneNumber(content); phone != "" {
			if err := repos.UpdateCustomerPhone(ctx, h.DB, customer.ID, phone); err != nil {
				log.Printf("webhook: update customer phone: %v", err)
			}
			if err := repos.UpdateCandidatePhone(ctx, h.DB, customer.ID, phone); err != nil {
				log.Printf("webhook: update candidate phone: %v", err)
			}
		}
	}

	// If Zalo sends an image, ask AI service whether this is an ID card.
	if channel == models.ChannelZalo && msgType == models.TypeImage {
		info, ok := h.detectIDCard(ctx, content)
		if ok {
			if err := repos.UpdateCandidateIDCard(ctx, h.DB, customer.ID, content, info); err != nil {
				log.Printf("webhook: update candidate id-card: %v", err)
			}
		}
	}

	// Forward to AI service — pass external page ID so AI can fetch config and tokens
	h.forwardToAI(ctx, conv.ID, customer, externalPageID, fanpageID, channel, msgType, content)
}

// logMessage is called when admin is active — resolves fanpage UUID then logs message.
func (h *WebhookHandler) logMessage(
	ctx context.Context,
	fanpageID, senderID string, channel, msgType, content, role string,
) {
	// fanpageID here is already the internal UUID (resolved before calling logMessage)
	customer, err := repos.UpsertCustomer(ctx, h.DB, fanpageID, senderID, channel)
	if err != nil {
		return
	}
	conv, err := repos.UpsertConversation(ctx, h.DB, customer.ID, fanpageID, channel)
	if err != nil {
		return
	}
	mediaURL := ""
	if msgType == models.TypeImage || msgType == models.TypeAudio {
		mediaURL = content
	}
	_ = repos.InsertMessage(ctx, h.DB, conv.ID, role, msgType, content, mediaURL)
}

type aiRequest struct {
	ConversationID string `json:"conversationId"`
	CustomerID     string `json:"customerId"`
	CustomerName   string `json:"customerName"`
	FanpageID      string `json:"fanpageId"`      // internal UUID
	ExternalPageID string `json:"externalPageId"` // FB page_id / Zalo OA ID (for config lookup & send API)
	Channel        string `json:"channel"`
	SenderID       string `json:"senderId"` // PSID (Messenger) or ZaloID
	MessageType    string `json:"messageType"`
	Content        string `json:"content"`
	Timestamp      int64  `json:"timestamp"`
}

func (h *WebhookHandler) forwardToAI(
	ctx context.Context,
	convID string,
	customer *models.Customer,
	externalPageID, fanpageID, channel, msgType, content string,
) {
	if h.AIServiceURL == "" {
		log.Println("webhook: AI_SERVICE_URL not set — skipping forward")
		return
	}

	// Resolve the actual sender ID (PSID or ZaloID) for reply routing
	senderID := customer.PSID
	if channel == models.ChannelZalo {
		senderID = customer.ZaloID
	}

	payload := aiRequest{
		ConversationID: convID,
		CustomerID:     customer.ID,
		CustomerName:   customer.Name,
		FanpageID:      fanpageID,
		ExternalPageID: externalPageID,
		Channel:        channel,
		SenderID:       senderID,
		MessageType:    msgType,
		Content:        content,
		Timestamp:      time.Now().Unix(),
	}

	body, _ := json.Marshal(payload)
	req, err := http.NewRequestWithContext(ctx, http.MethodPost, h.AIServiceURL+"/process", bytes.NewReader(body))
	if err != nil {
		log.Printf("webhook: build ai request: %v", err)
		return
	}
	req.Header.Set("Content-Type", "application/json")

	resp, err := http.DefaultClient.Do(req)
	if err != nil {
		log.Printf("webhook: forward to AI: %v", err)
		return
	}
	defer resp.Body.Close()
	log.Printf("webhook: AI responded %d for conv %s", resp.StatusCode, convID)
}

// ── Helpers ───────────────────────────────────────────────────────────────────

func verifyHMAC(body []byte, secret, signature, prefix string) bool {
	mac := hmac.New(sha256.New, []byte(secret))
	mac.Write(body)
	expected := prefix + hex.EncodeToString(mac.Sum(nil))
	return strings.EqualFold(expected, signature)
}

type idCardDetectRequest struct {
	ImageURL string `json:"imageUrl"`
	Channel  string `json:"channel"`
}

type idCardDetectResponse struct {
	IsIDCard         bool           `json:"isIdCard"`
	Confidence       float64        `json:"confidence"`
	FullName         string         `json:"fullName"`
	IDCardNumber     string         `json:"idCardNumber"`
	PermanentAddress string         `json:"permanentAddress"`
	CurrentAddress   string         `json:"currentAddress"`
	IssueDate        string         `json:"issueDate"`
	DateOfBirth      string         `json:"dateOfBirth"`
	Gender           string         `json:"gender"`
	Raw              map[string]any `json:"raw"`
}

func (h *WebhookHandler) detectIDCard(ctx context.Context, imageURL string) (repos.IDCardInfo, bool) {
	if h.AIServiceURL == "" || imageURL == "" {
		return repos.IDCardInfo{}, false
	}

	reqBody, _ := json.Marshal(idCardDetectRequest{
		ImageURL: imageURL,
		Channel:  models.ChannelZalo,
	})
	req, err := http.NewRequestWithContext(ctx, http.MethodPost, h.AIServiceURL+"/analyze/id-card", bytes.NewReader(reqBody))
	if err != nil {
		log.Printf("webhook: build id-card request: %v", err)
		return repos.IDCardInfo{}, false
	}
	req.Header.Set("Content-Type", "application/json")

	resp, err := http.DefaultClient.Do(req)
	if err != nil {
		log.Printf("webhook: id-card call failed: %v", err)
		return repos.IDCardInfo{}, false
	}
	defer resp.Body.Close()

	if resp.StatusCode != http.StatusOK {
		return repos.IDCardInfo{}, false
	}

	var out idCardDetectResponse
	if err := json.NewDecoder(resp.Body).Decode(&out); err != nil {
		log.Printf("webhook: decode id-card response: %v", err)
		return repos.IDCardInfo{}, false
	}
	if !out.IsIDCard {
		return repos.IDCardInfo{}, false
	}

	return repos.IDCardInfo{
		FullName:         out.FullName,
		IDCardNumber:     out.IDCardNumber,
		PermanentAddress: out.PermanentAddress,
		CurrentAddress:   out.CurrentAddress,
		IssueDate:        out.IssueDate,
		DateOfBirth:      out.DateOfBirth,
		Gender:           out.Gender,
		Confidence:       out.Confidence,
		Raw:              out.Raw,
	}, true
}

func extractPhoneNumber(text string) string {
	match := vnPhoneRegex.FindString(text)
	if match == "" {
		return ""
	}
	normalized := normalizePhone(match)
	if len(normalized) < 10 || len(normalized) > 11 {
		return ""
	}
	return normalized
}

func normalizePhone(input string) string {
	var b strings.Builder
	for _, r := range input {
		if r >= '0' && r <= '9' {
			b.WriteRune(r)
		}
	}
	s := b.String()
	if strings.HasPrefix(s, "84") {
		s = "0" + strings.TrimPrefix(s, "84")
	}
	if strings.HasPrefix(s, "0084") {
		s = "0" + strings.TrimPrefix(s, "0084")
	}
	return s
}
