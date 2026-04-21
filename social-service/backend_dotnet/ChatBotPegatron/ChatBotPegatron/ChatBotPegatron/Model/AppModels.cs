using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChatBotPegatron.Model;

public sealed class SsoRequest
{
    public string Ticket { get; set; } = "";
}

public sealed class CoreVerifyResponse
{
    public CoreUser User { get; set; } = new();
    public string Error { get; set; } = "";
}

public sealed class CoreUser
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class UpdateCustomerBody
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string FunnelStage { get; set; } = "";
    public string Notes { get; set; } = "";
    public int LeadScore { get; set; }
}

public sealed class HandoffBody
{
    public string Action { get; set; } = "";
}

public sealed class UpdateLeadBody
{
    public string Status { get; set; } = "";
    public string? Note { get; set; }
}

public sealed class UpdateMediaBody
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Url { get; set; } = "";
    public string MimeType { get; set; } = "";
    public List<string>? Tags { get; set; }
}

public sealed class LogBotMessageBody
{
    public string ConversationId { get; set; } = "";
    public string? Role { get; set; }
    public string? Type { get; set; }
    public string Content { get; set; } = "";
    public string? MediaUrl { get; set; }
}

public sealed class CreateLeadBody
{
    public string CustomerId { get; set; } = "";
    public string? FanpageId { get; set; }
    public string? ConversationId { get; set; }
    public string Phone { get; set; } = "";
}

public sealed class SendFacebookReplyBody
{
    public string ExternalPageId { get; set; } = "";
    public string RecipientPsid { get; set; } = "";
    public string Text { get; set; } = "";
    public string? ConversationId { get; set; }
    public string? Role { get; set; }
}

public sealed class UpdateCustomerInternalBody
{
    public string CustomerId { get; set; } = "";
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public string? FunnelStage { get; set; }
    public string? Notes { get; set; }
    public int? LeadScore { get; set; }
}

public sealed class Fanpage
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Channel { get; set; } = "";
    public string PageId { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public bool BotEnabled { get; set; } = true;
    public int HandoffMinutes { get; set; } = 30;
    public string ZaloNotifyPhone { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Customer
{
    public string Id { get; set; } = "";
    public string Psid { get; set; } = "";
    public string ZaloId { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string AvatarUrl { get; set; } = "";
    public string FunnelStage { get; set; } = "";
    public int LeadScore { get; set; }
    public string Notes { get; set; } = "";
    public DateTime LastSeenAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Conversation
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string Channel { get; set; } = "";
    public string Status { get; set; } = "";
    public bool AdminActive { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class MessageItem
{
    public string Id { get; set; } = "";
    public string ConversationId { get; set; } = "";
    public string Role { get; set; } = "";
    public string Type { get; set; } = "";
    public string Content { get; set; } = "";
    public string MediaUrl { get; set; } = "";
    public DateTime SentAt { get; set; }
}

public sealed class Lead
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string FanpageName { get; set; } = "";
    public string FunnelStage { get; set; } = "";
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
    public string ConversationId { get; set; } = "";
    public DateTime DetectedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class MediaItem
{
    public string Id { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Url { get; set; } = "";
    public string MimeType { get; set; } = "";
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}

public sealed class StatsSummary
{
    public int TotalLeadsToday { get; set; }
    public int ActiveConversations { get; set; }
    public double AvgResponseTimeSec { get; set; }
    public double ResponseRate24h { get; set; }
    public int TotalCustomers { get; set; }
    public int AdminHandoffCountToday { get; set; }
}

public sealed class ConversionPoint
{
    public string Date { get; set; } = "";
    public int Leads { get; set; }
    public int Contacted { get; set; }
    public int Converted { get; set; }
    public double Rate { get; set; }
}

public sealed class QualityJob
{
    public string Id { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string JobType { get; set; } = "";
    public string RulesContent { get; set; } = "";
    public string RulesConfig { get; set; } = "";
    public string SkipConditions { get; set; } = "";
    public string AiProvider { get; set; } = "";
    public string AiModel { get; set; } = "";
    public string ScheduleType { get; set; } = "";
    public string ScheduleCron { get; set; } = "";
    public string OutputConfig { get; set; } = "";
    public bool Active { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
    public string LastRunStatus { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class QualityJobRun
{
    public string Id { get; set; } = "";
    public string JobId { get; set; } = "";
    public string Status { get; set; } = "";
    public string TriggeredBy { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string Summary { get; set; } = "";
    public string ErrorMessage { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class QualityResult
{
    public string Id { get; set; } = "";
    public string JobRunId { get; set; } = "";
    public string ConversationId { get; set; } = "";
    public string ResultType { get; set; } = "";
    public string Verdict { get; set; } = "";
    public int Score { get; set; }
    public string RuleName { get; set; } = "";
    public string Evidence { get; set; } = "";
    public string Explanation { get; set; } = "";
    public string Suggestion { get; set; } = "";
    public string Detail { get; set; } = "";
    public string AiRawResponse { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class AiResponse
{
    public string Content { get; set; } = "";
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public string Model { get; set; } = "";
    public string Provider { get; set; } = "";
}

public sealed class MediaDb
{
    public string Id { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Url { get; set; } = "";
    public string MimeType { get; set; } = "";
    public string TagsJson { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }

    public MediaItem ToMedia()
    {
        return new MediaItem
        {
            Id = Id,
            FanpageId = FanpageId,
            Name = Name,
            Category = Category,
            Url = Url,
            MimeType = MimeType,
            Tags = JsonSerializer.Deserialize<List<string>>(TagsJson) ?? [],
            CreatedAt = CreatedAt
        };
    }
}

public sealed class ConvRow
{
    public string Id { get; set; } = "";
    public string FanpageId { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
}

public sealed class MsgRow
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime SentAt { get; set; }
}

public sealed class IdCardInfo
{
    public string FullName { get; set; } = "";
    public string IdCardNumber { get; set; } = "";
    public string PermanentAddress { get; set; } = "";
    public string CurrentAddress { get; set; } = "";
    public string IssueDate { get; set; } = "";
    public string DateOfBirth { get; set; } = "";
    public string Gender { get; set; } = "";
    public double Confidence { get; set; }
    public Dictionary<string, object?> Raw { get; set; } = [];
}

public sealed class FbPayload
{
    [JsonPropertyName("object")]
    public string Object { get; set; } = "";

    [JsonPropertyName("entry")]
    public List<FbEntry> Entry { get; set; } = [];
}

public sealed class FbEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("messaging")]
    public List<FbMessaging> Messaging { get; set; } = [];
}

public sealed class FbMessaging
{
    [JsonPropertyName("sender")]
    public FbSender Sender { get; set; } = new();

    [JsonPropertyName("recipient")]
    public FbRecipient Recipient { get; set; } = new();

    [JsonPropertyName("message")]
    public FbMessage? Message { get; set; }
}

public sealed class FbSender
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
}

public sealed class FbRecipient
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
}

public sealed class FbMessage
{
    [JsonPropertyName("mid")]
    public string Mid { get; set; } = "";

    [JsonPropertyName("is_echo")]
    public bool? IsEcho { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("attachments")]
    public List<FbAttachment>? Attachments { get; set; }
}

public sealed class FbAttachment
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("payload")]
    public Dictionary<string, object?>? Payload { get; set; }
}

public sealed class FbUserProfile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";

    [JsonPropertyName("first_name")]
    public string FirstName { get; set; } = "";

    [JsonPropertyName("last_name")]
    public string LastName { get; set; } = "";

    [JsonPropertyName("profile_pic")]
    public string ProfilePic { get; set; } = "";
}

public sealed class FbSendMessageResponse
{
    [JsonPropertyName("recipient_id")]
    public string RecipientId { get; set; } = "";

    [JsonPropertyName("message_id")]
    public string MessageId { get; set; } = "";
}

public sealed class AiProcessResponse
{
    public string Status { get; set; } = "";
    public string ConversationId { get; set; } = "";
    public string Response { get; set; } = "";
    public string DetectedPhone { get; set; } = "";
    public string Error { get; set; } = "";
}

public sealed class AiHistoryItem
{
    public string Role { get; set; } = "";
    public string Type { get; set; } = "text";
    public string Content { get; set; } = "";
    public long Timestamp { get; set; }
}

public sealed class AiMessageEnvelope
{
    public string Role { get; set; } = "user";
    public string Type { get; set; } = "text";
    public string Content { get; set; } = "";
    public long Timestamp { get; set; }
}

public sealed class ConversationSummaryRecord
{
    public string ConversationId { get; set; } = "";
    public string SummaryText { get; set; } = "";
    public int SummaryVersion { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class ZaloPayload
{
    [JsonPropertyName("app_id")]
    public string AppId { get; set; } = "";

    [JsonPropertyName("event_name")]
    public string EventName { get; set; } = "";

    [JsonPropertyName("sender")]
    public ZaloSender Sender { get; set; } = new();

    [JsonPropertyName("recipient")]
    public ZaloRecipient Recipient { get; set; } = new();

    [JsonPropertyName("message")]
    public ZaloMessage Message { get; set; } = new();

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }
}

public sealed class ZaloSender
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
}

public sealed class ZaloRecipient
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
}

public sealed class ZaloMessage
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    [JsonPropertyName("attachments")]
    public List<ZaloAttachment>? Attachments { get; set; }
}

public sealed class ZaloAttachment
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("payload")]
    public Dictionary<string, object?>? Payload { get; set; }
}

public sealed class IdCardDetectResponse
{
    public bool IsIdCard { get; set; }
    public double Confidence { get; set; }
    public string? FullName { get; set; }
    public string? IdCardNumber { get; set; }
    public string? PermanentAddress { get; set; }
    public string? CurrentAddress { get; set; }
    public string? IssueDate { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public Dictionary<string, object?>? Raw { get; set; }
}

public sealed class QcOutput
{
    public string Verdict { get; set; } = "";
    public int Score { get; set; }
    public string? Review { get; set; }
    public string? Summary { get; set; }
    public List<QcViolation>? Violations { get; set; }
}

public sealed class QcViolation
{
    public string? Severity { get; set; }
    public string? Rule { get; set; }
    public string? Evidence { get; set; }
    public string? Explanation { get; set; }
    public string? Suggestion { get; set; }
}

public sealed class ClassificationOutput
{
    public List<ClsTag>? Tags { get; set; }
    public string? Summary { get; set; }
}

public sealed class ClsTag
{
    [JsonPropertyName("rule_name")]
    public string? RuleName { get; set; }

    public double Confidence { get; set; }
    public string? Evidence { get; set; }
    public string? Explanation { get; set; }
}

public sealed class BotOutput
{
    public int Score { get; set; }
    public string? Verdict { get; set; }
    public List<string>? Strengths { get; set; }
    public List<string>? Weaknesses { get; set; }
    public List<string>? Suggestions { get; set; }
    public string? Summary { get; set; }
}

public sealed class ClaudeResponse
{
    public string? Model { get; set; }
    public List<ClaudeContent>? Content { get; set; }
    public ClaudeUsage? Usage { get; set; }
}

public sealed class ClaudeContent
{
    public string? Type { get; set; }
    public string? Text { get; set; }
}

public sealed class ClaudeUsage
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
}

public sealed class GeminiResponse
{
    public List<GeminiCandidate>? Candidates { get; set; }
    public GeminiUsage? UsageMetadata { get; set; }
}

public sealed class GeminiCandidate
{
    public GeminiContent? Content { get; set; }
}

public sealed class GeminiContent
{
    public List<GeminiPart>? Parts { get; set; }
}

public sealed class GeminiPart
{
    public string? Text { get; set; }
}

public sealed class GeminiUsage
{
    public int PromptTokenCount { get; set; }
    public int CandidatesTokenCount { get; set; }
}
