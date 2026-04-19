package ai

import "context"

// AIResponse holds the AI response text and token usage metrics.
type AIResponse struct {
	Content      string
	InputTokens  int
	OutputTokens int
	Model        string
	Provider     string // "claude" | "gemini"
}

// BatchItem represents one conversation to be analysed in a single batch call.
type BatchItem struct {
	ConversationID string
	Transcript     string
}

// AIProvider is the interface every AI backend must satisfy.
type AIProvider interface {
	// AnalyzeChat sends systemPrompt + chatTranscript and returns a structured response.
	AnalyzeChat(ctx context.Context, systemPrompt, chatTranscript string) (AIResponse, error)

	// AnalyzeChatBatch sends multiple conversations in one call.
	// The Content field of the returned AIResponse is a JSON array ordered by items.
	AnalyzeChatBatch(ctx context.Context, systemPrompt string, items []BatchItem) (AIResponse, error)
}

// CalculateCostUSD returns the estimated USD cost for a given provider/model and token counts.
func CalculateCostUSD(provider, model string, inputTokens, outputTokens int) float64 {
	var inputRate, outputRate float64 // per million tokens

	switch provider {
	case "claude":
		switch model {
		case "claude-haiku-4-5-20251001", "claude-haiku-4-5":
			inputRate, outputRate = 0.80, 4.00
		case "claude-sonnet-4-6", "claude-sonnet-4-20250514", "claude-sonnet-4-5-20250929":
			inputRate, outputRate = 3.00, 15.00
		case "claude-opus-4", "claude-opus-4-6":
			inputRate, outputRate = 15.00, 75.00
		default:
			inputRate, outputRate = 3.00, 15.00
		}
	case "gemini":
		switch model {
		case "gemini-2.0-flash":
			inputRate, outputRate = 0.075, 0.30
		case "gemini-2.5-pro":
			inputRate, outputRate = 1.25, 10.00
		default:
			inputRate, outputRate = 0.075, 0.30
		}
	default:
		return 0
	}

	return (float64(inputTokens)*inputRate + float64(outputTokens)*outputRate) / 1_000_000
}
