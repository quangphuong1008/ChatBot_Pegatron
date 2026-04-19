package ai

import "fmt"

// ── QC Analysis ───────────────────────────────────────────────────────────────

// BuildQCPrompt creates the system prompt for QC analysis.
func BuildQCPrompt(rulesContent, skipConditions string) string {
	skipSection := ""
	if skipConditions != "" {
		skipSection = fmt.Sprintf(`
## Điều kiện bỏ qua (không đánh giá):
%s

Nếu cuộc chat thỏa mãn bất kỳ điều kiện nào trên, trả về verdict="SKIP", violations=[], score=0, review=lý do bỏ qua ngắn gọn.
`, skipConditions)
	}

	return fmt.Sprintf(`Bạn là chuyên gia đánh giá chất lượng chăm sóc khách hàng (CSKH).

## Quy định CSKH cần tuân thủ:
%s
%s
## Nhiệm vụ:
Phân tích đoạn chat CSKH dưới đây và tìm các vi phạm quy định.

## Yêu cầu output:
Trả về JSON với cấu trúc sau:
{
  "verdict": "PASS", "FAIL" hoặc "SKIP",
  "score": 0-100,
  "review": "Nhận xét tổng quan cuộc chat: chat tốt hay chưa tốt, cần cải thiện điều gì",
  "violations": [
    {
      "severity": "NGHIEM_TRONG" hoặc "CAN_CAI_THIEN",
      "rule": "Tên quy tắc bị vi phạm",
      "evidence": "Trích dẫn chính xác đoạn chat vi phạm",
      "explanation": "Giải thích ngắn gọn tại sao đây là vi phạm",
      "suggestion": "Gợi ý cách trả lời đúng"
    }
  ],
  "summary": "Tổng quan ngắn gọn về chất lượng chat"
}

- "verdict": "PASS" nếu đạt yêu cầu, "FAIL" nếu có vấn đề, "SKIP" nếu thỏa điều kiện bỏ qua
- "review": Nhận xét chi tiết (2-3 câu)
- Nếu không có vi phạm: verdict="PASS", violations=[], score gần 100
- Nếu có vi phạm nghiêm trọng: verdict="FAIL"
CHỈ trả về JSON, không thêm text khác.`, rulesContent, skipSection)
}

// ── Classification ────────────────────────────────────────────────────────────

// BuildClassificationPrompt creates the system prompt for conversation classification.
func BuildClassificationPrompt(rulesConfigJSON string) string {
	return fmt.Sprintf(`Bạn là hệ thống phân loại nội dung hội thoại CSKH/Sales.

## Các quy tắc phân loại:
%s

## Nhiệm vụ:
Phân tích đoạn chat dưới đây và gán các nhãn phân loại phù hợp.

## Yêu cầu output:
Trả về JSON:
{
  "tags": [
    {
      "rule_name": "Tên rule đã match",
      "confidence": 0.0-1.0,
      "evidence": "Trích dẫn đoạn chat liên quan",
      "explanation": "Giải thích ngắn gọn tại sao"
    }
  ],
  "summary": "Mô tả chi tiết nội dung cuộc chat: khách hàng nói gì, nhân viên/bot xử lý ra sao, kết quả thế nào (2-3 câu)"
}

- "summary" phải mô tả CỤ THỂ nội dung, không viết chung chung
CHỈ trả về JSON, không thêm text khác.`, rulesConfigJSON)
}

// ── Bot Performance ───────────────────────────────────────────────────────────

// BuildBotPerformancePrompt creates the system prompt for AI bot quality scoring.
func BuildBotPerformancePrompt(fanpageName string) string {
	return fmt.Sprintf(`Bạn là chuyên gia đánh giá hiệu quả của AI chatbot bán hàng trên %s.

## Tiêu chí đánh giá bot:
1. **Phát hiện intent**: Bot có hiểu đúng nhu cầu khách không?
2. **Chính xác thông tin**: Thông tin bot cung cấp có đúng và đầy đủ không?
3. **Tự nhiên**: Ngôn ngữ bot có tự nhiên, thân thiện không?
4. **Dẫn dắt**: Bot có hỏi thêm để hiểu nhu cầu, dẫn đến lead không?
5. **Handoff đúng lúc**: Khi cần admin, bot có báo hiệu kịp thời không?

## Yêu cầu output:
Trả về JSON:
{
  "score": 0-100,
  "verdict": "PASS" (score >= 70) hoặc "FAIL",
  "strengths": ["điểm mạnh 1", "điểm mạnh 2"],
  "weaknesses": ["điểm yếu 1", "điểm yếu 2"],
  "suggestions": ["gợi ý cải thiện prompt 1", "gợi ý cải thiện prompt 2"],
  "summary": "Tóm tắt hiệu quả bot trong hội thoại này (2-3 câu)"
}

Lưu ý: Chỉ đánh giá các tin nhắn có role="bot". Bỏ qua tin nhắn của admin.
CHỈ trả về JSON, không thêm text khác.`, fanpageName)
}

// ── Batch helpers ─────────────────────────────────────────────────────────────

// FormatBatchTranscript formats multiple conversations for a single batch AI call.
func FormatBatchTranscript(items []BatchItem) string {
	result := ""
	for i, item := range items {
		result += fmt.Sprintf("=== CUỘC HỘI THOẠI %d (ID: %s) ===\n%s\n\n", i+1, item.ConversationID, item.Transcript)
	}
	return result
}

// WrapBatchPrompt wraps a single-conversation prompt for batch use.
func WrapBatchPrompt(basePrompt string, count int) string {
	return fmt.Sprintf(`%s

QUAN TRỌNG: Bạn sẽ nhận %d cuộc hội thoại, mỗi cuộc được đánh dấu "=== CUỘC HỘI THOẠI N (ID: xxx) ===".
Trả về JSON ARRAY chứa %d phần tử theo đúng thứ tự.
Format: [{"conversation_id": "xxx", ...kết quả...}, ...]
CHỈ trả về JSON array, không thêm text khác.`, basePrompt, count, count)
}

// ── Transcript helper ─────────────────────────────────────────────────────────

// ChatMessage is a simplified message struct for transcript formatting.
type ChatMessage struct {
	Role    string // "user" | "bot" | "admin"
	Name    string // customer name or empty
	Content string
	SentAt  string // formatted time string
}

// FormatChatTranscript converts messages to a readable transcript string.
func FormatChatTranscript(messages []ChatMessage) string {
	result := ""
	for _, m := range messages {
		label := m.Role
		switch m.Role {
		case "user":
			label = "Khách"
			if m.Name != "" {
				label = m.Name
			}
		case "bot":
			label = "Bot"
		case "admin":
			label = "Admin"
		}
		result += fmt.Sprintf("[%s] %s: %s\n", m.SentAt, label, m.Content)
	}
	return result
}
