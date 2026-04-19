package ai

import (
	"context"
	"fmt"

	"github.com/anthropics/anthropic-sdk-go"
	"github.com/anthropics/anthropic-sdk-go/option"
)

var claudeHTTPClient = NewHTTPClientWithTimeout()

// ClaudeProvider calls the Anthropic Messages API.
type ClaudeProvider struct {
	apiKey    string
	model     string
	maxTokens int
	baseURL   string
}

func NewClaudeProvider(apiKey, model string, maxTokens int, baseURL string) *ClaudeProvider {
	if model == "" {
		model = "claude-sonnet-4-6"
	}
	if maxTokens <= 0 {
		maxTokens = 16384
	}
	return &ClaudeProvider{apiKey: apiKey, model: model, maxTokens: maxTokens, baseURL: baseURL}
}

func (c *ClaudeProvider) AnalyzeChat(ctx context.Context, systemPrompt, chatTranscript string) (AIResponse, error) {
	return withRetry(ctx, "claude", func() (AIResponse, error) {
		opts := []option.RequestOption{
			option.WithAPIKey(c.apiKey),
			option.WithHTTPClient(claudeHTTPClient),
		}
		if c.baseURL != "" {
			opts = append(opts, option.WithBaseURL(c.baseURL))
		}
		client := anthropic.NewClient(opts...)

		msg, err := client.Messages.New(ctx, anthropic.MessageNewParams{
			Model:     anthropic.Model(c.model),
			MaxTokens: int64(c.maxTokens),
			System:    []anthropic.TextBlockParam{{Text: systemPrompt}},
			Messages:  []anthropic.MessageParam{anthropic.NewUserMessage(anthropic.NewTextBlock(chatTranscript))},
		})
		if err != nil {
			return AIResponse{}, fmt.Errorf("claude api: %w", err)
		}

		var text string
		for _, block := range msg.Content {
			if block.Type == "text" {
				text = block.Text
				break
			}
		}
		if text == "" {
			return AIResponse{}, fmt.Errorf("claude returned empty content")
		}

		return AIResponse{
			Content:      text,
			InputTokens:  int(msg.Usage.InputTokens),
			OutputTokens: int(msg.Usage.OutputTokens),
			Model:        string(msg.Model),
			Provider:     "claude",
		}, nil
	})
}

func (c *ClaudeProvider) AnalyzeChatBatch(ctx context.Context, systemPrompt string, items []BatchItem) (AIResponse, error) {
	return c.AnalyzeChat(ctx, WrapBatchPrompt(systemPrompt, len(items)), FormatBatchTranscript(items))
}
