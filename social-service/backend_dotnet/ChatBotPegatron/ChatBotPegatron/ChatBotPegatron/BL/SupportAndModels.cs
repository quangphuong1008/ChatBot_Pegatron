using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Net.Http.Json;
using Cronos;
using Dapper;
using Npgsql;
using ChatBotPegatron.DL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.BL;

public sealed class QualityScheduler(
    NpgsqlDataSource db,
    QualityAnalyzer analyzer,
    ILogger<QualityScheduler> logger
) : BackgroundService
{
    private readonly Dictionary<string, CronEntry> _jobs = [];
    private static readonly TimeZoneInfo VnTz = LoadVnTimeZone();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var conn = await db.OpenConnectionAsync(stoppingToken);
        await Repo.MarkStuckRunsFailed(conn);
        await ReloadJobs(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            await Tick(stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    public async Task ReloadJobs(CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        var jobs = await Repo.ListActiveQualityCronJobs(conn);
        var wanted = jobs.ToDictionary(x => x.Id, x => x);
        foreach (var old in _jobs.Keys.Except(wanted.Keys).ToList()) _jobs.Remove(old);
        foreach (var job in jobs)
        {
            if (!CronExpression.TryParse(job.ScheduleCron, CronFormat.Standard, out var cron) || cron is null) continue;
            _jobs[job.Id] = new CronEntry(job, cron);
        }
    }

    public async Task<string?> TriggerManual(string jobId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        var job = await Repo.GetQualityJob(conn, jobId);
        if (job is null) return null;
        var run = new QualityJobRun { JobId = job.Id, Status = "running", TriggeredBy = "manual", StartedAt = DateTime.UtcNow, Summary = "{}" };
        await Repo.CreateQualityJobRun(conn, run);
        _ = Task.Run(() => analyzer.RunWithRun(job, run, 0, false));
        return run.Id;
    }

    public async Task<string?> TriggerTest(string jobId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        var job = await Repo.GetQualityJob(conn, jobId);
        if (job is null) return null;
        var run = new QualityJobRun { JobId = job.Id, Status = "running", TriggeredBy = "manual", StartedAt = DateTime.UtcNow, Summary = "{}" };
        await Repo.CreateQualityJobRun(conn, run);
        _ = Task.Run(() => analyzer.RunWithRun(job, run, 5, true));
        return run.Id;
    }

    private async Task Tick(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var (id, entry) in _jobs)
        {
            var next = entry.Cron.GetNextOccurrence(entry.LastCheckedUtc ?? now.AddMinutes(-1), VnTz, false);
            entry.LastCheckedUtc = now;
            if (next is null) continue;
            if (entry.LastRunMinuteUtc == next.Value.UtcDateTime.ToString("yyyyMMddHHmm")) continue;
            if (next <= now)
            {
                entry.LastRunMinuteUtc = next.Value.UtcDateTime.ToString("yyyyMMddHHmm");
                logger.LogInformation("[quality] cron firing job={Name}", entry.Job.Name);
                _ = Task.Run(() => analyzer.RunJob(entry.Job), ct);
            }
        }
        await Task.CompletedTask;
    }

    private static TimeZoneInfo LoadVnTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch { return TimeZoneInfo.Utc; }
    }

    private sealed class CronEntry(QualityJob job, CronExpression cron)
    {
        public QualityJob Job { get; } = job;
        public CronExpression Cron { get; } = cron;
        public DateTimeOffset? LastCheckedUtc { get; set; }
        public string LastRunMinuteUtc { get; set; } = "";
    }
}

public sealed class QualityAnalyzer(
    NpgsqlDataSource db,
    HttpClient httpClient,
    AppConfig cfg,
    ILogger<QualityAnalyzer> logger
)
{
    private static readonly TimeZoneInfo VnTz = LoadVnTimeZone();

    public Task RunJob(QualityJob job) => Run(job, 0, false, "scheduler");
    public Task RunWithRun(QualityJob job, QualityJobRun run, int maxConv, bool fullRerun) => RunCore(job, run, maxConv, fullRerun);

    public async Task ScoreConversation(string convId, string fanpageId)
    {
        await using var conn = await db.OpenConnectionAsync();
        var job = await Repo.FindActiveBotPerformanceJob(conn, fanpageId);
        if (job is null) return;
        var msgs = await FetchMessages(conn, convId, null);
        if (msgs.Count == 0 || msgs.All(x => x.Role != "bot")) return;

        var provider = await BuildProvider(conn, job);
        var fp = await Repo.GetFanpage(conn, fanpageId);
        var prompt = AiPrompts.BuildBotPerformancePrompt(fp?.Name ?? "");
        var resp = await provider.AnalyzeChat(prompt, BuildTranscript(msgs));

        var run = new QualityJobRun
        {
            JobId = job.Id,
            Status = "running",
            TriggeredBy = "auto",
            StartedAt = DateTime.UtcNow,
            Summary = "{}"
        };
        await Repo.CreateQualityJobRun(conn, run);

        var (cnt, passed) = await SaveResults(conn, run.Id, convId, "bot_performance", resp.Content);
        var end = DateTime.UtcNow;
        run.Status = "success";
        run.FinishedAt = end;
        run.Summary = SummaryJson(1, 1, passed ? 1 : 0, 0, cnt);
        await Repo.UpdateQualityJobRun(conn, run);
        await Repo.UpdateQualityJobLastRun(conn, job.Id, "success", end);
    }

    private async Task Run(QualityJob job, int maxConv, bool fullRerun, string triggeredBy)
    {
        await using var conn = await db.OpenConnectionAsync();
        var run = new QualityJobRun
        {
            JobId = job.Id,
            Status = "running",
            TriggeredBy = triggeredBy,
            StartedAt = DateTime.UtcNow,
            Summary = "{}"
        };
        await Repo.CreateQualityJobRun(conn, run);
        await RunCore(job, run, maxConv, fullRerun);
    }

    private async Task RunCore(QualityJob job, QualityJobRun run, int maxConv, bool fullRerun)
    {
        await using var conn = await db.OpenConnectionAsync();
        try
        {
            var provider = await BuildProvider(conn, job);
            var since = fullRerun || maxConv > 0 ? (DateTime?)null : (job.LastRunAt ?? DateTime.UtcNow.AddHours(-24));
            var convs = await FetchConversations(conn, job.FanpageId, since, maxConv);

            var issues = 0;
            var pass = 0;
            var analyzed = 0;
            var errs = 0;

            await Repo.UpdateQualityJobRunSummary(conn, run.Id, SummaryJson(convs.Count, 0, 0, 0, 0));
            foreach (var conv in convs)
            {
                var msgs = await FetchMessages(conn, conv.Id, since);
                if (msgs.Count == 0) continue;
                var prompt = BuildPrompt(job, "");
                AiResponse aiResp;
                try
                {
                    aiResp = await provider.AnalyzeChat(prompt, BuildTranscript(msgs));
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "[quality] AI error conv={ConvId}", conv.Id);
                    errs++;
                    await Repo.UpdateQualityJobRunSummary(conn, run.Id, SummaryJson(convs.Count, analyzed, pass, errs, issues));
                    continue;
                }

                analyzed++;
                var (cnt, passed) = await SaveResults(conn, run.Id, conv.Id, job.JobType, aiResp.Content);
                issues += cnt;
                if (passed) pass++;
                await Repo.UpdateQualityJobRunSummary(conn, run.Id, SummaryJson(convs.Count, analyzed, pass, errs, issues));
            }

            var status = analyzed == 0 && errs > 0 ? "error" : "success";
            run.Status = status;
            run.FinishedAt = DateTime.UtcNow;
            run.Summary = SummaryJson(convs.Count, analyzed, pass, errs, issues);
            run.ErrorMessage = status == "error" ? $"AI errors: {errs}/{convs.Count} conversations failed" : "";
            await Repo.UpdateQualityJobRun(conn, run);
            if (maxConv == 0) await Repo.UpdateQualityJobLastRun(conn, job.Id, status, run.FinishedAt.Value);
        }
        catch (Exception ex)
        {
            run.Status = "error";
            run.FinishedAt = DateTime.UtcNow;
            run.ErrorMessage = ex.Message;
            await Repo.UpdateQualityJobRun(conn, run);
            logger.LogError(ex, "[quality] run fail job={JobId}", job.Id);
        }
    }

    private async Task<List<ConvRow>> FetchConversations(IDbConnection conn, string fanpageId, DateTime? since, int limit)
    {
        var where = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(fanpageId)) { where.Append(" AND fanpage_id=@fanpageId"); p.Add("fanpageId", fanpageId); }
        if (since is not null) { where.Append(" AND updated_at > @since"); p.Add("since", since); }
        var sql = $"SELECT id, fanpage_id AS fanpageId, updated_at AS updatedAt FROM conversations {where} ORDER BY updated_at DESC";
        if (limit > 0) sql += $" LIMIT {limit}";
        var rows = await conn.QueryAsync<ConvRow>(sql, p);
        return rows.AsList();
    }

    private async Task<List<MsgRow>> FetchMessages(IDbConnection conn, string convId, DateTime? since)
    {
        var p = new DynamicParameters();
        p.Add("convId", convId);
        var sql = "SELECT role, content, sent_at AS sentAt FROM messages WHERE conversation_id=@convId";
        if (since is not null) { sql += " AND sent_at > @since"; p.Add("since", since); }
        sql += " ORDER BY sent_at ASC";
        var rows = await conn.QueryAsync<MsgRow>(sql, p);
        return rows.AsList();
    }

    private async Task<(int count, bool passed)> SaveResults(IDbConnection conn, string runId, string convId, string jobType, string aiResponse)
    {
        aiResponse = StripCodeFences(aiResponse);
        if (jobType == "qc_analysis")
        {
            var qc = JsonSerializer.Deserialize<QcOutput>(aiResponse);
            if (qc is null) return (0, false);
            var detail = JsonSerializer.Serialize(new { review = qc.Review, summary = qc.Summary });
            await Repo.InsertQualityResult(conn, new QualityResult
            {
                JobRunId = runId,
                ConversationId = convId,
                ResultType = "conversation_evaluation",
                Verdict = qc.Verdict,
                Score = qc.Score,
                Evidence = qc.Review ?? "",
                Detail = detail,
                AiRawResponse = aiResponse
            });
            if (qc.Verdict == "SKIP") return (0, false);
            var c = 0;
            foreach (var v in qc.Violations ?? [])
            {
                await Repo.InsertQualityResult(conn, new QualityResult
                {
                    JobRunId = runId,
                    ConversationId = convId,
                    ResultType = "qc_violation",
                    Verdict = v.Severity ?? "",
                    RuleName = v.Rule ?? "",
                    Evidence = v.Evidence ?? "",
                    Explanation = v.Explanation ?? "",
                    Suggestion = v.Suggestion ?? "",
                    AiRawResponse = aiResponse
                });
                c++;
            }
            return (c, qc.Verdict == "PASS");
        }
        if (jobType == "classification")
        {
            var cls = JsonSerializer.Deserialize<ClassificationOutput>(aiResponse);
            if (cls is null) return (0, false);
            await Repo.InsertQualityResult(conn, new QualityResult
            {
                JobRunId = runId,
                ConversationId = convId,
                ResultType = "conversation_evaluation",
                Verdict = "PASS",
                Evidence = cls.Summary ?? "",
                Detail = JsonSerializer.Serialize(new { summary = cls.Summary }),
                AiRawResponse = aiResponse
            });
            var c = 0;
            foreach (var t in cls.Tags ?? [])
            {
                await Repo.InsertQualityResult(conn, new QualityResult
                {
                    JobRunId = runId,
                    ConversationId = convId,
                    ResultType = "classification_tag",
                    RuleName = t.RuleName ?? "",
                    Evidence = t.Evidence ?? "",
                    Explanation = t.Explanation ?? "",
                    Detail = JsonSerializer.Serialize(new { confidence = t.Confidence }),
                    AiRawResponse = aiResponse
                });
                c++;
            }
            return (c, true);
        }

        var bot = JsonSerializer.Deserialize<BotOutput>(aiResponse);
        if (bot is null) return (0, false);
        await Repo.InsertQualityResult(conn, new QualityResult
        {
            JobRunId = runId,
            ConversationId = convId,
            ResultType = "bot_score",
            Verdict = bot.Verdict ?? "",
            Score = bot.Score,
            Evidence = bot.Summary ?? "",
            Detail = JsonSerializer.Serialize(new { strengths = bot.Strengths, weaknesses = bot.Weaknesses, suggestions = bot.Suggestions, summary = bot.Summary }),
            AiRawResponse = aiResponse
        });
        var pass = bot.Verdict == "PASS";
        return (pass ? 0 : 1, pass);
    }

    private async Task<IAiProvider> BuildProvider(IDbConnection conn, QualityJob job)
    {
        var settings = await Repo.GetAllQualitySettings(conn);
        var provider = settings.TryGetValue("ai_provider", out var p) && !string.IsNullOrWhiteSpace(p) ? p : (job.AiProvider ?? "claude");
        var model = settings.TryGetValue("ai_model", out var m) && !string.IsNullOrWhiteSpace(m) ? m : (job.AiModel ?? "claude-sonnet-4-6");
        settings.TryGetValue("ai_api_key", out var key);
        settings.TryGetValue("ai_base_url", out var baseUrl);
        if (string.IsNullOrWhiteSpace(key)) throw new Exception("ai_api_key not configured â€” go to Quality -> Settings");
        return provider == "gemini"
            ? new GeminiProvider(httpClient, key!, model, baseUrl ?? "")
            : new ClaudeProvider(httpClient, key!, model, baseUrl ?? "");
    }

    private static string BuildTranscript(List<MsgRow> msgs)
    {
        var sb = new StringBuilder();
        foreach (var m in msgs)
        {
            var label = m.Role switch
            {
                "user" => "KhÃ¡ch",
                "bot" => "Bot",
                "admin" => "Admin",
                _ => m.Role
            };
            sb.Append('[').Append(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(m.SentAt, DateTimeKind.Utc), VnTz).ToString("HH:mm")).Append("] ");
            sb.Append(label).Append(": ").Append(m.Content).Append('\n');
        }
        return sb.ToString();
    }

    private static string BuildPrompt(QualityJob job, string fanpageName) => job.JobType switch
    {
        "qc_analysis" => AiPrompts.BuildQCPrompt(job.RulesContent ?? "", job.SkipConditions ?? ""),
        "classification" => AiPrompts.BuildClassificationPrompt(job.RulesConfig ?? ""),
        "bot_performance" => AiPrompts.BuildBotPerformancePrompt(string.IsNullOrWhiteSpace(fanpageName) ? "fanpage" : fanpageName),
        _ => ""
    };

    private static string StripCodeFences(string s)
    {
        var x = s.Trim();
        if (x.StartsWith("```"))
        {
            var firstNl = x.IndexOf('\n');
            if (firstNl >= 0) x = x[(firstNl + 1)..];
            var end = x.LastIndexOf("```", StringComparison.Ordinal);
            if (end >= 0) x = x[..end];
        }
        return x.Trim();
    }

    private static string SummaryJson(int found, int analyzed, int passed, int errors, int issues) =>
        JsonSerializer.Serialize(new
        {
            conversations_found = found,
            conversations_analyzed = analyzed,
            conversations_passed = passed,
            conversations_errors = errors,
            issues_found = issues
        });

    private static TimeZoneInfo LoadVnTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch { return TimeZoneInfo.Utc; }
    }
}

public static class WebhookService
{
    private static readonly Regex VnPhoneRegex = new(@"(?i)(?:\+?84|0)(?:[0-9][\s\.\-]?){8,10}", RegexOptions.Compiled);

    public static bool VerifyHmacSha256(string body, string secret, string signature, string prefix)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        var expected = prefix + Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(expected, signature, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task ProcessFacebookPayload(FbPayload payload, NpgsqlDataSource db, AppConfig cfg, HttpClient http)
    {
        if (payload.Object != "page") return;
        foreach (var entry in payload.Entry)
        {
            var fanpageId = entry.Id;
            foreach (var ev in entry.Messaging)
            {
                if (ev.Message is null) continue;
                var psid = ev.Sender.Id;
                var content = ev.Message.Text ?? "";
                var msgType = "text";
                if (ev.Message.Attachments?.Count > 0)
                {
                    var att = ev.Message.Attachments[0];
                    if (att.Type == "audio") { msgType = "audio"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
                    if (att.Type == "image") { msgType = "image"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
                }
                await HandleIncomingMessage(db, cfg, http, fanpageId, psid, "messenger", msgType, content);
            }
        }
    }

    public static async Task ProcessZaloPayload(ZaloPayload payload, NpgsqlDataSource db, AppConfig cfg, HttpClient http)
    {
        if (payload.EventName is not ("user_send_text" or "user_send_image" or "user_send_audio")) return;
        var zaloId = payload.Sender.Id;
        var oaId = payload.Recipient.Id;
        var content = payload.Message.Text ?? "";
        var msgType = "text";
        if (payload.Message.Attachments?.Count > 0)
        {
            var att = payload.Message.Attachments[0];
            if (payload.EventName == "user_send_image") { msgType = "image"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
            if (payload.EventName == "user_send_audio") { msgType = "audio"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
        }
        await HandleIncomingMessage(db, cfg, http, oaId, zaloId, "zalo", msgType, content);
    }

    private static async Task HandleIncomingMessage(NpgsqlDataSource db, AppConfig cfg, HttpClient http, string externalPageId, string senderId, string channel, string msgType, string content)
    {
        await using var conn = await db.OpenConnectionAsync();
        var fanpage = await Repo.GetFanpageByPageId(conn, externalPageId);
        if (fanpage is null) return;
        var customer = await Repo.UpsertCustomer(conn, fanpage.Id, senderId, channel);
        await Repo.EnsureCandidateProfile(conn, customer.Id, fanpage.Id, channel, senderId, customer.Name);

        var conv = await Repo.UpsertConversation(conn, customer.Id, fanpage.Id, channel);
        var mediaUrl = msgType is "image" or "audio" ? content : "";
        await Repo.InsertMessage(conn, conv.Id, "user", msgType, content, mediaUrl);

        if (msgType == "text")
        {
            var phone = ExtractPhoneNumber(content);
            if (!string.IsNullOrWhiteSpace(phone))
            {
                await Repo.UpdateCustomerPhone(conn, customer.Id, phone);
                await Repo.UpdateCandidatePhone(conn, customer.Id, phone);
            }
        }

        if (channel == "zalo" && msgType == "image")
        {
            var idCard = await DetectIdCard(cfg, http, content);
            if (idCard is not null)
            {
                await Repo.UpdateCandidateIdCard(conn, customer.Id, content, idCard);
            }
        }

        if (!string.IsNullOrWhiteSpace(cfg.AiServiceUrl))
        {
            var payload = new
            {
                conversationId = conv.Id,
                customerId = customer.Id,
                customerName = customer.Name,
                fanpageId = fanpage.Id,
                externalPageId,
                channel,
                senderId = channel == "zalo" ? customer.ZaloId : customer.Psid,
                messageType = msgType,
                content,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            try
            {
                await http.PostAsJsonAsync($"{cfg.AiServiceUrl}/process", payload);
            }
            catch { }
        }
    }

    private static async Task<IdCardInfo?> DetectIdCard(AppConfig cfg, HttpClient http, string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(cfg.AiServiceUrl) || string.IsNullOrWhiteSpace(imageUrl)) return null;
        try
        {
            var resp = await http.PostAsJsonAsync($"{cfg.AiServiceUrl}/analyze/id-card", new { imageUrl, channel = "zalo" });
            if (!resp.IsSuccessStatusCode) return null;
            var body = await resp.Content.ReadFromJsonAsync<IdCardDetectResponse>();
            if (body is null || !body.IsIdCard) return null;
            return new IdCardInfo
            {
                FullName = body.FullName ?? "",
                IdCardNumber = body.IdCardNumber ?? "",
                PermanentAddress = body.PermanentAddress ?? "",
                CurrentAddress = body.CurrentAddress ?? "",
                IssueDate = body.IssueDate ?? "",
                DateOfBirth = body.DateOfBirth ?? "",
                Gender = body.Gender ?? "",
                Confidence = body.Confidence,
                Raw = body.Raw ?? new Dictionary<string, object?>()
            };
        }
        catch
        {
            return null;
        }
    }

    private static string ExtractPhoneNumber(string text)
    {
        var m = VnPhoneRegex.Match(text);
        if (!m.Success) return "";
        var normalized = NormalizePhone(m.Value);
        return normalized.Length is >= 10 and <= 11 ? normalized : "";
    }

    private static string NormalizePhone(string input)
    {
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0084", StringComparison.Ordinal)) return "0" + digits[4..];
        if (digits.StartsWith("84", StringComparison.Ordinal)) return "0" + digits[2..];
        return digits;
    }
}

public interface IAiProvider
{
    Task<AiResponse> AnalyzeChat(string systemPrompt, string transcript);
}

public sealed class ClaudeProvider(HttpClient http, string apiKey, string model, string baseUrl) : IAiProvider
{
    public Task<AiResponse> AnalyzeChat(string systemPrompt, string transcript) =>
        AiRetry.WithRetry("claude", async () =>
        {
            var url = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.anthropic.com/v1/messages" : $"{baseUrl.TrimEnd('/')}/v1/messages";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");
            req.Content = JsonContent.Create(new
            {
                model = string.IsNullOrWhiteSpace(model) ? "claude-sonnet-4-6" : model,
                max_tokens = 16384,
                system = systemPrompt,
                messages = new[] { new { role = "user", content = transcript } }
            });
            using var resp = await http.SendAsync(req);
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode) throw new Exception(json);
            var parsed = JsonSerializer.Deserialize<ClaudeResponse>(json) ?? throw new Exception("invalid claude response");
            var text = parsed.Content?.FirstOrDefault(x => x.Type == "text")?.Text ?? "";
            if (string.IsNullOrWhiteSpace(text)) throw new Exception("claude returned empty content");
            return new AiResponse { Content = text, InputTokens = parsed.Usage?.InputTokens ?? 0, OutputTokens = parsed.Usage?.OutputTokens ?? 0, Model = parsed.Model ?? model, Provider = "claude" };
        });
}

public sealed class GeminiProvider(HttpClient http, string apiKey, string model, string baseUrl) : IAiProvider
{
    public Task<AiResponse> AnalyzeChat(string systemPrompt, string transcript) =>
        AiRetry.WithRetry("gemini", async () =>
        {
            var m = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model;
            var host = string.IsNullOrWhiteSpace(baseUrl) ? "https://generativelanguage.googleapis.com" : baseUrl.TrimEnd('/');
            var url = $"{host}/v1beta/models/{m}:generateContent?key={Uri.EscapeDataString(apiKey)}";
            var body = new
            {
                system_instruction = new { parts = new[] { new { text = systemPrompt } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = transcript } } } }
            };
            var resp = await http.PostAsJsonAsync(url, body);
            var json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode) throw new Exception(json);
            var parsed = JsonSerializer.Deserialize<GeminiResponse>(json) ?? throw new Exception("invalid gemini response");
            var text = parsed.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text ?? "";
            if (string.IsNullOrWhiteSpace(text)) throw new Exception("gemini returned empty content");
            return new AiResponse
            {
                Content = text,
                InputTokens = parsed.UsageMetadata?.PromptTokenCount ?? 0,
                OutputTokens = parsed.UsageMetadata?.CandidatesTokenCount ?? 0,
                Model = m,
                Provider = "gemini"
            };
        });
}

public static class AiRetry
{
    public static async Task<AiResponse> WithRetry(string provider, Func<Task<AiResponse>> fn)
    {
        var delay = TimeSpan.FromSeconds(5);
        Exception? last = null;
        for (var attempt = 0; attempt <= 3; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(delay);
                delay = TimeSpan.FromSeconds(delay.TotalSeconds * 3);
            }
            try
            {
                return await fn();
            }
            catch (Exception ex)
            {
                last = ex;
                var msg = ex.Message;
                var retryable =
                    msg.Contains("429", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("rate", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("quota", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("500", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("502", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("503", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("529", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("connection", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("reset", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("EOF", StringComparison.OrdinalIgnoreCase);
                if (!retryable) throw;
            }
        }
        throw new Exception($"{provider} failed after retries", last);
    }
}

public static class AiPrompts
{
    public static string BuildQCPrompt(string rulesContent, string skipConditions)
    {
        var skipSection = string.IsNullOrWhiteSpace(skipConditions) ? "" : $$"""
        ## Äiá»u kiá»‡n bá» qua (khÃ´ng Ä‘Ã¡nh giÃ¡):
        {{skipConditions}}

        Náº¿u cuá»™c chat thá»a mÃ£n báº¥t ká»³ Ä‘iá»u kiá»‡n nÃ o trÃªn, tráº£ vá» verdict="SKIP", violations=[], score=0, review=lÃ½ do bá» qua ngáº¯n gá»n.
        """;

        return $$"""
        Báº¡n lÃ  chuyÃªn gia Ä‘Ã¡nh giÃ¡ cháº¥t lÆ°á»£ng chÄƒm sÃ³c khÃ¡ch hÃ ng (CSKH).

        ## Quy Ä‘á»‹nh CSKH cáº§n tuÃ¢n thá»§:
        {{rulesContent}}
        {{skipSection}}
        ## Nhiá»‡m vá»¥:
        PhÃ¢n tÃ­ch Ä‘oáº¡n chat CSKH dÆ°á»›i Ä‘Ã¢y vÃ  tÃ¬m cÃ¡c vi pháº¡m quy Ä‘á»‹nh.

        ## YÃªu cáº§u output:
        Tráº£ vá» JSON vá»›i cáº¥u trÃºc:
        {
          "verdict": "PASS", "FAIL" hoáº·c "SKIP",
          "score": 0-100,
          "review": "Nháº­n xÃ©t tá»•ng quan cuá»™c chat: chat tá»‘t hay chÆ°a tá»‘t, cáº§n cáº£i thiá»‡n Ä‘iá»u gÃ¬",
          "violations": [
            {
              "severity": "NGHIEM_TRONG" hoáº·c "CAN_CAI_THIEN",
              "rule": "TÃªn quy táº¯c bá»‹ vi pháº¡m",
              "evidence": "TrÃ­ch dáº«n chÃ­nh xÃ¡c Ä‘oáº¡n chat vi pháº¡m",
              "explanation": "Giáº£i thÃ­ch ngáº¯n gá»n táº¡i sao Ä‘Ã¢y lÃ  vi pháº¡m",
              "suggestion": "Gá»£i Ã½ cÃ¡ch tráº£ lá»i Ä‘Ãºng"
            }
          ],
          "summary": "Tá»•ng quan ngáº¯n gá»n vá» cháº¥t lÆ°á»£ng chat"
        }
        CHá»ˆ tráº£ vá» JSON, khÃ´ng thÃªm text khÃ¡c.
        """;
    }

    public static string BuildClassificationPrompt(string rulesConfigJson) =>
        $$"""
        Báº¡n lÃ  há»‡ thá»‘ng phÃ¢n loáº¡i ná»™i dung há»™i thoáº¡i CSKH/Sales.

        ## CÃ¡c quy táº¯c phÃ¢n loáº¡i:
        {{rulesConfigJson}}

        ## Nhiá»‡m vá»¥:
        PhÃ¢n tÃ­ch Ä‘oáº¡n chat dÆ°á»›i Ä‘Ã¢y vÃ  gÃ¡n cÃ¡c nhÃ£n phÃ¢n loáº¡i phÃ¹ há»£p.

        ## YÃªu cáº§u output:
        Tráº£ vá» JSON:
        {
          "tags": [
            {
              "rule_name": "TÃªn rule Ä‘Ã£ match",
              "confidence": 0.0-1.0,
              "evidence": "TrÃ­ch dáº«n Ä‘oáº¡n chat liÃªn quan",
              "explanation": "Giáº£i thÃ­ch ngáº¯n gá»n táº¡i sao"
            }
          ],
          "summary": "MÃ´ táº£ chi tiáº¿t ná»™i dung cuá»™c chat (2-3 cÃ¢u)"
        }
        CHá»ˆ tráº£ vá» JSON, khÃ´ng thÃªm text khÃ¡c.
        """;

    public static string BuildBotPerformancePrompt(string fanpageName) =>
        $$"""
        Báº¡n lÃ  chuyÃªn gia Ä‘Ã¡nh giÃ¡ hiá»‡u quáº£ cá»§a AI chatbot bÃ¡n hÃ ng trÃªn {{fanpageName}}.

        ## TiÃªu chÃ­ Ä‘Ã¡nh giÃ¡ bot:
        1. PhÃ¡t hiá»‡n intent
        2. ChÃ­nh xÃ¡c thÃ´ng tin
        3. Tá»± nhiÃªn
        4. Dáº«n dáº¯t
        5. Handoff Ä‘Ãºng lÃºc

        ## YÃªu cáº§u output:
        {
          "score": 0-100,
          "verdict": "PASS" hoáº·c "FAIL",
          "strengths": ["..."],
          "weaknesses": ["..."],
          "suggestions": ["..."],
          "summary": "..."
        }
        CHá»ˆ tráº£ vá» JSON, khÃ´ng thÃªm text khÃ¡c.
        """;
}

