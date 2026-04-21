using System.Text;

namespace ChatBotPegatron.BL;

public interface IChatPromptBuilder
{
    string BuildPromptForAi(
        string fanpageName,
        string channel,
        string summary,
        IReadOnlyCollection<MessageItem> history,
        string latestUserMessage);

    string BuildConversationSummary(string existingSummary, IReadOnlyCollection<MessageItem> history);
}

public sealed class ChatPromptBuilder : IChatPromptBuilder
{
    public string BuildPromptForAi(
        string fanpageName,
        string channel,
        string summary,
        IReadOnlyCollection<MessageItem> history,
        string latestUserMessage)
    {
        var page = string.IsNullOrWhiteSpace(fanpageName) ? "Chatbot Service" : fanpageName.Trim();
        var channelLabel = channel == "zalo" ? "Zalo OA" : "Facebook Messenger";
        var sb = new StringBuilder();
        sb.AppendLine($"Context source: {page} - {channelLabel}");
        sb.AppendLine();
        sb.AppendLine("Conversation summary:");
        sb.AppendLine(string.IsNullOrWhiteSpace(summary) ? "(empty)" : summary.Trim());
        sb.AppendLine();
        sb.AppendLine("Conversation history:");
        foreach (var msg in history.TakeLast(60))
        {
            var role = msg.Role?.Trim().ToLowerInvariant() switch
            {
                "bot" => "assistant",
                "admin" => "assistant",
                _ => "user"
            };
            sb.AppendLine($"- {role}: {(msg.Content ?? "").Trim()}");
        }
        sb.AppendLine();
        sb.AppendLine("Latest user message:");
        sb.AppendLine(string.IsNullOrWhiteSpace(latestUserMessage) ? "(empty)" : latestUserMessage.Trim());
        sb.AppendLine();
        sb.AppendLine("Task: Reply naturally and helpfully based on the provided context.");
        return sb.ToString().Trim();
    }

    public string BuildConversationSummary(string existingSummary, IReadOnlyCollection<MessageItem> history)
    {
        if (history.Count == 0)
        {
            return existingSummary ?? "";
        }

        var latest = history
            .TakeLast(20)
            .Select(m =>
            {
                var role = m.Role switch
                {
                    "bot" => "Bot",
                    "admin" => "Admin",
                    _ => "Khach"
                };
                return $"{role}: {(m.Content ?? "").Trim()}";
            })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(existingSummary))
        {
            sb.AppendLine("Tom tat cu:");
            sb.AppendLine(existingSummary.Trim());
            sb.AppendLine();
        }
        sb.AppendLine("Dien bien gan nhat:");
        foreach (var line in latest)
        {
            sb.Append("- ").AppendLine(line);
        }

        var outText = sb.ToString().Trim();
        return outText.Length <= 3000 ? outText : outText[..3000];
    }
}
