package ai

import (
	"context"
	"fmt"

	"google.golang.org/genai"
)

// GeminiProvider calls the Google Gemini API.
type GeminiProvider struct {
	apiKey  string
	model   string
	baseURL string
}

func NewGeminiProvider(apiKey, model, baseURL string) *GeminiProvider {
	if model == "" {
		model = "gemini-2.5-flash"
	}
	return &GeminiProvider{apiKey: apiKey, model: model, baseURL: baseURL}
}

func (g *GeminiProvider) AnalyzeChat(ctx context.Context, systemPrompt, chatTranscript string) (AIResponse, error) {
	return withRetry(ctx, "gemini", func() (AIResponse, error) {
		cfg := &genai.ClientConfig{
			APIKey:     g.apiKey,
			Backend:    genai.BackendGeminiAPI,
			HTTPClient: NewHTTPClientWithTimeout(),
		}
		if g.baseURL != "" {
			cfg.HTTPOptions = genai.HTTPOptions{BaseURL: g.baseURL}
		}

		client, err := genai.NewClient(ctx, cfg)
		if err != nil {
			return AIResponse{}, fmt.Errorf("gemini client: %w", err)
		}

		result, err := client.Models.GenerateContent(ctx, g.model, genai.Text(chatTranscript),
			&genai.GenerateContentConfig{
				SystemInstruction: genai.NewContentFromText(systemPrompt, "user"),
			},
		)
		if err != nil {
			return AIResponse{}, fmt.Errorf("gemini api: %w", err)
		}

		text := result.Text()
		if text == "" {
			return AIResponse{}, fmt.Errorf("gemini returned empty content")
		}

		resp := AIResponse{Content: text, Model: g.model, Provider: "gemini"}
		if result.UsageMetadata != nil {
			resp.InputTokens = int(result.UsageMetadata.PromptTokenCount)
			resp.OutputTokens = int(result.UsageMetadata.CandidatesTokenCount)
		}
		return resp, nil
	})
}

func (g *GeminiProvider) AnalyzeChatBatch(ctx context.Context, systemPrompt string, items []BatchItem) (AIResponse, error) {
	return g.AnalyzeChat(ctx, WrapBatchPrompt(systemPrompt, len(items)), FormatBatchTranscript(items))
}
