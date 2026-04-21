using System.Data;
using System.Text;
using System.Text.Json;
using Dapper;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

public static class Repo
{
    public static async Task<List<Fanpage>> ListFanpages(IDbConnection db) =>
        (await db.QueryAsync<Fanpage>(
            """
            SELECT id, name, channel, page_id AS pageId, bot_enabled AS botEnabled, handoff_minutes AS handoffMinutes,
                   zalo_notify_phone AS zaloNotifyPhone, created_at AS createdAt, updated_at AS updatedAt
            FROM fanpages ORDER BY created_at DESC
            """)).AsList();

    public static Task<Fanpage?> GetFanpageByPageId(IDbConnection db, string pageId) =>
        db.QueryFirstOrDefaultAsync<Fanpage>(
            """
            SELECT id, name, channel, page_id AS pageId, access_token AS accessToken, bot_enabled AS botEnabled,
                   handoff_minutes AS handoffMinutes, zalo_notify_phone AS zaloNotifyPhone, created_at AS createdAt, updated_at AS updatedAt
            FROM fanpages WHERE page_id = @pageId LIMIT 1
            """, new { pageId });

    public static Task<Fanpage?> GetFanpage(IDbConnection db, string id) =>
        db.QueryFirstOrDefaultAsync<Fanpage>(
            """
            SELECT id, name, channel, page_id AS pageId, access_token AS accessToken, bot_enabled AS botEnabled,
                   handoff_minutes AS handoffMinutes, zalo_notify_phone AS zaloNotifyPhone, created_at AS createdAt, updated_at AS updatedAt
            FROM fanpages WHERE id = @id
            """, new { id });

    public static async Task<Fanpage> CreateFanpage(IDbConnection db, Fanpage f)
    {
        f.Id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;
        f.CreatedAt = now;
        f.UpdatedAt = now;
        if (f.HandoffMinutes == 0) f.HandoffMinutes = 30;
        await db.ExecuteAsync(
            """
            INSERT INTO fanpages (id, name, channel, page_id, access_token, bot_enabled, handoff_minutes, zalo_notify_phone, created_at, updated_at)
            VALUES (@Id, @Name, @Channel, @PageId, @AccessToken, @BotEnabled, @HandoffMinutes, @ZaloNotifyPhone, @CreatedAt, @UpdatedAt)
            """, f);
        return f;
    }

    public static Task UpdateFanpage(IDbConnection db, Fanpage f)
    {
        f.UpdatedAt = DateTime.UtcNow;
        return db.ExecuteAsync(
            """
            UPDATE fanpages SET name=@Name, access_token=@AccessToken, bot_enabled=@BotEnabled,
                handoff_minutes=@HandoffMinutes, zalo_notify_phone=@ZaloNotifyPhone, updated_at=@UpdatedAt
            WHERE id=@Id
            """, f);
    }

    public static Task DeleteFanpage(IDbConnection db, string id) => db.ExecuteAsync("DELETE FROM fanpages WHERE id=@id", new { id });

    public static async Task<Customer> UpsertCustomer(IDbConnection db, string fanpageId, string senderId, string channel)
    {
        var col = channel == "zalo" ? "zalo_id" : "psid";
        var existing = await db.QueryFirstOrDefaultAsync<Customer>(
            $"""
            SELECT id, psid, zalo_id AS zaloId, fanpage_id AS fanpageId, name, phone, avatar_url AS avatarUrl,
                   funnel_stage AS funnelStage, lead_score AS leadScore, notes, last_seen_at AS lastSeenAt, created_at AS createdAt
            FROM customers WHERE fanpage_id=@fanpageId AND {col}=@senderId LIMIT 1
            """, new { fanpageId, senderId });
        if (existing is not null)
        {
            await db.ExecuteAsync("UPDATE customers SET last_seen_at=@now WHERE id=@id", new { now = DateTime.UtcNow, id = existing.Id });
            return existing;
        }

        var id = Guid.NewGuid().ToString();
        var now2 = DateTime.UtcNow;
        var psid = channel == "messenger" ? senderId : "";
        var zaloId = channel == "zalo" ? senderId : "";
        await db.ExecuteAsync(
            """
            INSERT INTO customers (id, psid, zalo_id, fanpage_id, name, phone, avatar_url, funnel_stage, lead_score, notes, last_seen_at, created_at)
            VALUES (@id, @psid, @zaloId, @fanpageId, @name, '', '', 'cold', 0, '', @now2, @now2)
            """,
            new { id, psid, zaloId, fanpageId, name = senderId, now2 });

        return new Customer
        {
            Id = id,
            Psid = psid,
            ZaloId = zaloId,
            FanpageId = fanpageId,
            Name = senderId,
            FunnelStage = "cold",
            LeadScore = 0,
            LastSeenAt = now2,
            CreatedAt = now2
        };
    }

    public static Task<Customer?> GetCustomer(IDbConnection db, string id) =>
        db.QueryFirstOrDefaultAsync<Customer>(
            """
            SELECT id, psid, zalo_id AS zaloId, fanpage_id AS fanpageId, name, phone, avatar_url AS avatarUrl,
                   funnel_stage AS funnelStage, lead_score AS leadScore, notes, last_seen_at AS lastSeenAt, created_at AS createdAt
            FROM customers WHERE id=@id
            """, new { id });

    public static async Task<List<Customer>> ListCustomers(IDbConnection db, string fanpageId, string stage, string search, int limit, int offset)
    {
        var where = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(fanpageId)) { where.Append(" AND fanpage_id=@fanpageId"); p.Add("fanpageId", fanpageId); }
        if (!string.IsNullOrWhiteSpace(stage)) { where.Append(" AND funnel_stage=@stage"); p.Add("stage", stage); }
        if (!string.IsNullOrWhiteSpace(search)) { where.Append(" AND (name ILIKE @like OR phone ILIKE @like)"); p.Add("like", $"%{search}%"); }
        p.Add("limit", limit); p.Add("offset", offset);
        var rows = await db.QueryAsync<Customer>(
            $"""
            SELECT id, psid, zalo_id AS zaloId, fanpage_id AS fanpageId, name, phone, avatar_url AS avatarUrl,
                   funnel_stage AS funnelStage, lead_score AS leadScore, notes, last_seen_at AS lastSeenAt, created_at AS createdAt
            FROM customers {where} ORDER BY last_seen_at DESC LIMIT @limit OFFSET @offset
            """, p);
        return rows.AsList();
    }

    public static Task UpdateCustomer(IDbConnection db, string id, string name, string phone, string stage, string notes, int leadScore) =>
        db.ExecuteAsync(
            """
            UPDATE customers SET name=@name, phone=@phone, funnel_stage=@stage, notes=@notes, lead_score=@leadScore
            WHERE id=@id
            """, new { id, name, phone, stage, notes, leadScore });

    public static async Task<Conversation> UpsertConversation(IDbConnection db, string customerId, string fanpageId, string channel)
    {
        var conv = await db.QueryFirstOrDefaultAsync<Conversation>(
            """
            SELECT id, customer_id AS customerId, fanpage_id AS fanpageId, channel, status,
                   admin_active AS adminActive, started_at AS startedAt, updated_at AS updatedAt
            FROM conversations
            WHERE customer_id=@customerId AND status!='closed'
            ORDER BY updated_at DESC LIMIT 1
            """, new { customerId });
        if (conv is not null)
        {
            await db.ExecuteAsync("UPDATE conversations SET updated_at=@now WHERE id=@id", new { now = DateTime.UtcNow, conv.Id });
            return conv;
        }

        var now = DateTime.UtcNow;
        var id = Guid.NewGuid().ToString();
        await db.ExecuteAsync(
            """
            INSERT INTO conversations (id, customer_id, fanpage_id, channel, status, admin_active, started_at, updated_at)
            VALUES (@id, @customerId, @fanpageId, @channel, 'active', false, @now, @now)
            """, new { id, customerId, fanpageId, channel, now });
        return new Conversation { Id = id, CustomerId = customerId, FanpageId = fanpageId, Channel = channel, Status = "active", StartedAt = now, UpdatedAt = now };
    }

    public static Task<Conversation?> GetConversation(IDbConnection db, string id) =>
        db.QueryFirstOrDefaultAsync<Conversation>(
            """
            SELECT id, customer_id AS customerId, fanpage_id AS fanpageId, channel, status,
                   admin_active AS adminActive, started_at AS startedAt, updated_at AS updatedAt
            FROM conversations WHERE id=@id
            """, new { id });

    public static async Task<List<Conversation>> ListConversations(IDbConnection db, string fanpageId, string status, int limit, int offset)
    {
        var where = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(fanpageId)) { where.Append(" AND c.fanpage_id=@fanpageId"); p.Add("fanpageId", fanpageId); }
        if (!string.IsNullOrWhiteSpace(status)) { where.Append(" AND c.status=@status"); p.Add("status", status); }
        p.Add("limit", limit); p.Add("offset", offset);
        var rows = await db.QueryAsync<Conversation>(
            $"""
            SELECT c.id, c.customer_id AS customerId, COALESCE(cu.name,'') AS customerName,
                   c.fanpage_id AS fanpageId, c.channel, c.status, c.admin_active AS adminActive,
                   c.started_at AS startedAt, c.updated_at AS updatedAt
            FROM conversations c
            LEFT JOIN customers cu ON cu.id = c.customer_id
            {where}
            ORDER BY c.updated_at DESC LIMIT @limit OFFSET @offset
            """, p);
        return rows.AsList();
    }

    public static Task SetConversationStatus(IDbConnection db, string id, string status, bool adminActive) =>
        db.ExecuteAsync("UPDATE conversations SET status=@status, admin_active=@adminActive, updated_at=@now WHERE id=@id",
            new { id, status, adminActive, now = DateTime.UtcNow });

    public static Task InsertMessage(IDbConnection db, string convId, string role, string type, string content, string mediaUrl) =>
        db.ExecuteAsync(
            """
            INSERT INTO messages (id, conversation_id, role, type, content, media_url, sent_at)
            VALUES (@id, @convId, @role, @type, @content, @mediaUrl, @now)
            """, new { id = Guid.NewGuid().ToString(), convId, role, type, content, mediaUrl, now = DateTime.UtcNow });

    public static async Task<List<MessageItem>> ListMessages(IDbConnection db, string convId, int limit, int offset)
    {
        var rows = await db.QueryAsync<MessageItem>(
            """
            SELECT id, conversation_id AS conversationId, role, type, content, COALESCE(media_url,'') AS mediaUrl, sent_at AS sentAt
            FROM messages WHERE conversation_id=@convId ORDER BY sent_at ASC LIMIT @limit OFFSET @offset
            """, new { convId, limit, offset });
        return rows.AsList();
    }

    public static Task EnsureConversationSummaryStore(IDbConnection db) =>
        db.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS conversation_summaries (
                conversation_id VARCHAR(36) PRIMARY KEY,
                summary_text TEXT NOT NULL DEFAULT '',
                summary_version INTEGER NOT NULL DEFAULT 1,
                updated_at TIMESTAMPTZ NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_conv_summaries_updated
                ON conversation_summaries(updated_at DESC);
            """
        );

    public static Task<ConversationSummaryRecord?> GetConversationSummary(IDbConnection db, string conversationId) =>
        db.QueryFirstOrDefaultAsync<ConversationSummaryRecord>(
            """
            SELECT conversation_id AS conversationId,
                   summary_text AS summaryText,
                   summary_version AS summaryVersion,
                   updated_at AS updatedAt
            FROM conversation_summaries
            WHERE conversation_id=@conversationId
            """,
            new { conversationId });

    public static Task UpsertConversationSummary(IDbConnection db, string conversationId, string summaryText) =>
        db.ExecuteAsync(
            """
            INSERT INTO conversation_summaries (conversation_id, summary_text, summary_version, updated_at)
            VALUES (@conversationId, @summaryText, 1, @now)
            ON CONFLICT (conversation_id)
            DO UPDATE SET
                summary_text = EXCLUDED.summary_text,
                summary_version = conversation_summaries.summary_version + 1,
                updated_at = EXCLUDED.updated_at
            """,
            new
            {
                conversationId,
                summaryText,
                now = DateTime.UtcNow
            });

    public static async Task UpsertLead(IDbConnection db, string customerId, string fanpageId, string convId, string phone)
    {
        var id = await db.QueryFirstOrDefaultAsync<string>("SELECT id FROM leads WHERE customer_id=@customerId", new { customerId });
        if (!string.IsNullOrWhiteSpace(id))
        {
            await db.ExecuteAsync("UPDATE leads SET phone=@phone, status='pending', updated_at=@now WHERE id=@id",
                new { phone, now = DateTime.UtcNow, id });
            return;
        }
        var now2 = DateTime.UtcNow;
        await db.ExecuteAsync(
            """
            INSERT INTO leads (id, customer_id, fanpage_id, conversation_id, phone, status, note, detected_at, updated_at)
            VALUES (@id, @customerId, @fanpageId, @convId, @phone, 'pending', '', @now2, @now2)
            """, new { id = Guid.NewGuid().ToString(), customerId, fanpageId, convId, phone, now2 });
    }

    public static async Task<List<Lead>> ListLeads(IDbConnection db, string status, string fanpageId, int limit, int offset)
    {
        var where = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(status)) { where.Append(" AND l.status=@status"); p.Add("status", status); }
        if (!string.IsNullOrWhiteSpace(fanpageId)) { where.Append(" AND l.fanpage_id=@fanpageId"); p.Add("fanpageId", fanpageId); }
        p.Add("limit", limit); p.Add("offset", offset);
        var rows = await db.QueryAsync<Lead>(
            $"""
            SELECT l.id, l.customer_id AS customerId, COALESCE(c.name, '') AS customerName, l.fanpage_id AS fanpageId, COALESCE(f.name, '') AS fanpageName,
                   COALESCE(c.funnel_stage,'') AS funnelStage, l.status, l.note, l.conversation_id AS conversationId, l.phone,
                   l.detected_at AS detectedAt, l.updated_at AS updatedAt
            FROM leads l
            LEFT JOIN customers c ON c.id = l.customer_id
            LEFT JOIN fanpages f ON f.id = l.fanpage_id
            {where} ORDER BY l.detected_at DESC LIMIT @limit OFFSET @offset
            """, p);
        return rows.AsList();
    }

    public static Task UpdateLeadStatus(IDbConnection db, string id, string status, string note) =>
        db.ExecuteAsync("UPDATE leads SET status=@status, note=@note, updated_at=@now WHERE id=@id", new { id, status, note, now = DateTime.UtcNow });

    public static async Task<List<MediaItem>> ListMedia(IDbConnection db, string fanpageId, string category)
    {
        var where = new StringBuilder("WHERE 1=1");
        var p = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(fanpageId)) { where.Append(" AND fanpage_id=@fanpageId"); p.Add("fanpageId", fanpageId); }
        if (!string.IsNullOrWhiteSpace(category)) { where.Append(" AND category=@category"); p.Add("category", category); }
        var rows = await db.QueryAsync<MediaDb>(
            $"""
            SELECT id, fanpage_id AS fanpageId, name, category, url, mime_type AS mimeType, COALESCE(tags,'[]'::jsonb)::text AS tagsJson, created_at AS createdAt
            FROM media_library {where} ORDER BY created_at DESC
            """, p);
        return rows.Select(x => x.ToMedia()).ToList();
    }

    public static async Task<MediaItem?> GetMedia(IDbConnection db, string id)
    {
        var row = await db.QueryFirstOrDefaultAsync<MediaDb>(
            """
            SELECT id, fanpage_id AS fanpageId, name, category, url, mime_type AS mimeType, COALESCE(tags,'[]'::jsonb)::text AS tagsJson, created_at AS createdAt
            FROM media_library WHERE id=@id
            """, new { id });
        return row?.ToMedia();
    }

    public static async Task<MediaItem> CreateMedia(IDbConnection db, MediaItem item)
    {
        item.Id = Guid.NewGuid().ToString();
        item.CreatedAt = DateTime.UtcNow;
        item.Tags ??= [];
        await db.ExecuteAsync(
            """
            INSERT INTO media_library (id, fanpage_id, name, category, url, mime_type, tags, created_at)
            VALUES (@Id, @FanpageId, @Name, @Category, @Url, @MimeType, @tags::jsonb, @CreatedAt)
            """, new
            {
                item.Id,
                item.FanpageId,
                item.Name,
                item.Category,
                item.Url,
                item.MimeType,
                tags = JsonSerializer.Serialize(item.Tags),
                item.CreatedAt
            });
        return item;
    }

    public static Task UpdateMedia(IDbConnection db, string id, string name, string category, string url, string mimeType, List<string> tags) =>
        db.ExecuteAsync(
            """
            UPDATE media_library SET name=@name, category=@category, url=@url, mime_type=@mimeType, tags=@tags::jsonb
            WHERE id=@id
            """, new { id, name, category, url, mimeType, tags = JsonSerializer.Serialize(tags ?? []) });

    public static Task DeleteMedia(IDbConnection db, string id) => db.ExecuteAsync("DELETE FROM media_library WHERE id=@id", new { id });

    public static async Task<StatsSummary> GetStatsSummary(IDbConnection db)
    {
        var s = new StatsSummary();
        s.TotalLeadsToday = await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM leads WHERE detected_at::date = CURRENT_DATE");
        s.ActiveConversations = await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM conversations WHERE status='active'");
        s.TotalCustomers = await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM customers");
        s.AdminHandoffCountToday = await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM conversations WHERE status='admin' AND updated_at::date = CURRENT_DATE");
        s.AvgResponseTimeSec = 18.5;
        s.ResponseRate24h = 98.2;
        return s;
    }

    public static async Task<List<ConversionPoint>> GetConversionStats(IDbConnection db)
    {
        var rows = await db.QueryAsync<ConversionPoint>(
            """
            SELECT detected_at::date::text AS date,
                   COUNT(*) AS leads,
                   SUM(CASE WHEN status IN ('contacted','converted') THEN 1 ELSE 0 END) AS contacted,
                   SUM(CASE WHEN status='converted' THEN 1 ELSE 0 END) AS converted
            FROM leads
            WHERE detected_at >= CURRENT_DATE - INTERVAL '30 days'
            GROUP BY detected_at::date
            ORDER BY detected_at::date ASC
            """);
        var list = rows.AsList();
        foreach (var p in list) if (p.Leads > 0) p.Rate = (double)p.Converted / p.Leads * 100d;
        return list;
    }

    public static Task<string?> GetQualitySetting(IDbConnection db, string key) =>
        db.QueryFirstOrDefaultAsync<string>("SELECT value FROM quality_settings WHERE \"key\"=@key", new { key });

    public static Task SetQualitySetting(IDbConnection db, string key, string value) =>
        db.ExecuteAsync(
            """
            INSERT INTO quality_settings ("key", value, updated_at) VALUES (@key, @value, @now)
            ON CONFLICT ("key") DO UPDATE SET value = EXCLUDED.value, updated_at = EXCLUDED.updated_at
            """, new { key, value, now = DateTime.UtcNow });

    public static async Task<Dictionary<string, string>> GetAllQualitySettings(IDbConnection db)
    {
        var rows = await db.QueryAsync<(string key, string value)>("SELECT \"key\" AS key, value FROM quality_settings");
        return rows.ToDictionary(x => x.key, x => x.value);
    }

    public static async Task<List<QualityJob>> ListQualityJobs(IDbConnection db)
    {
        var rows = await db.QueryAsync<QualityJob>(QualityJobSelect + " ORDER BY created_at DESC");
        return rows.AsList();
    }

    public static Task<QualityJob?> GetQualityJob(IDbConnection db, string id) =>
        db.QueryFirstOrDefaultAsync<QualityJob>(QualityJobSelect + " WHERE id=@id", new { id });

    public static async Task CreateQualityJob(IDbConnection db, QualityJob j)
    {
        j.Id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;
        j.CreatedAt = now;
        j.UpdatedAt = now;
        if (string.IsNullOrWhiteSpace(j.OutputConfig)) j.OutputConfig = "[]";
        await db.ExecuteAsync(
            """
            INSERT INTO quality_jobs
            (id, fanpage_id, name, job_type, rules_content, rules_config, skip_conditions, ai_provider, ai_model,
             schedule_type, schedule_cron, output_config, active, last_run_at, last_run_status, created_at, updated_at)
            VALUES (@Id,@FanpageId,@Name,@JobType,@RulesContent,@RulesConfig,@SkipConditions,@AiProvider,@AiModel,
                    @ScheduleType,@ScheduleCron,@OutputConfig,@Active,@LastRunAt,@LastRunStatus,@CreatedAt,@UpdatedAt)
            """, j);
    }

    public static Task UpdateQualityJob(IDbConnection db, QualityJob j)
    {
        j.UpdatedAt = DateTime.UtcNow;
        return db.ExecuteAsync(
            """
            UPDATE quality_jobs SET fanpage_id=@FanpageId, name=@Name, job_type=@JobType, rules_content=@RulesContent,
                rules_config=@RulesConfig, skip_conditions=@SkipConditions, ai_provider=@AiProvider, ai_model=@AiModel,
                schedule_type=@ScheduleType, schedule_cron=@ScheduleCron, output_config=@OutputConfig, active=@Active, updated_at=@UpdatedAt
            WHERE id=@Id
            """, j);
    }

    public static Task DeleteQualityJob(IDbConnection db, string id) => db.ExecuteAsync("DELETE FROM quality_jobs WHERE id=@id", new { id });

    public static Task UpdateQualityJobLastRun(IDbConnection db, string jobId, string status, DateTime at) =>
        db.ExecuteAsync("UPDATE quality_jobs SET last_run_at=@at, last_run_status=@status, updated_at=@at WHERE id=@jobId", new { jobId, status, at });

    public static async Task<QualityJob?> FindActiveBotPerformanceJob(IDbConnection db, string fanpageId)
    {
        const string q = QualityJobSelect + " WHERE active = TRUE AND job_type='bot_performance' AND fanpage_id=@fanpageId LIMIT 1";
        if (!string.IsNullOrWhiteSpace(fanpageId))
        {
            var specific = await db.QueryFirstOrDefaultAsync<QualityJob>(q, new { fanpageId });
            if (specific is not null) return specific;
        }
        return await db.QueryFirstOrDefaultAsync<QualityJob>(q, new { fanpageId = "" });
    }

    public static async Task<List<QualityJob>> ListActiveQualityCronJobs(IDbConnection db)
    {
        var rows = await db.QueryAsync<QualityJob>(QualityJobSelect + " WHERE active = TRUE AND schedule_type = 'cron' AND schedule_cron != ''");
        return rows.AsList();
    }

    public static async Task CreateQualityJobRun(IDbConnection db, QualityJobRun r)
    {
        r.Id = Guid.NewGuid().ToString();
        r.CreatedAt = DateTime.UtcNow;
        await db.ExecuteAsync(
            """
            INSERT INTO quality_job_runs (id, job_id, status, triggered_by, started_at, finished_at, summary, error_message, created_at)
            VALUES (@Id,@JobId,@Status,@TriggeredBy,@StartedAt,@FinishedAt,@Summary,@ErrorMessage,@CreatedAt)
            """, r);
    }

    public static Task UpdateQualityJobRun(IDbConnection db, QualityJobRun r) =>
        db.ExecuteAsync(
            """
            UPDATE quality_job_runs SET status=@Status, finished_at=@FinishedAt, summary=@Summary, error_message=@ErrorMessage
            WHERE id=@Id
            """, r);

    public static Task UpdateQualityJobRunSummary(IDbConnection db, string runId, string summary) =>
        db.ExecuteAsync("UPDATE quality_job_runs SET summary=@summary WHERE id=@runId", new { runId, summary });

    public static async Task<List<QualityJobRun>> ListQualityJobRuns(IDbConnection db, string jobId, int limit)
    {
        var rows = await db.QueryAsync<QualityJobRun>(
            """
            SELECT id, job_id AS jobId, status, triggered_by AS triggeredBy, started_at AS startedAt, finished_at AS finishedAt,
                   summary, error_message AS errorMessage, created_at AS createdAt
            FROM quality_job_runs WHERE job_id=@jobId ORDER BY started_at DESC LIMIT @limit
            """, new { jobId, limit });
        return rows.AsList();
    }

    public static Task<QualityJobRun?> GetQualityJobRun(IDbConnection db, string id) =>
        db.QueryFirstOrDefaultAsync<QualityJobRun>(
            """
            SELECT id, job_id AS jobId, status, triggered_by AS triggeredBy, started_at AS startedAt, finished_at AS finishedAt,
                   summary, error_message AS errorMessage, created_at AS createdAt
            FROM quality_job_runs WHERE id=@id
            """, new { id });

    public static Task MarkStuckRunsFailed(IDbConnection db) =>
        db.ExecuteAsync(
            """
            UPDATE quality_job_runs
            SET status='error', finished_at=@now, error_message='GiÃ¡n Ä‘oáº¡n do server khá»Ÿi Ä‘á»™ng láº¡i. Vui lÃ²ng cháº¡y láº¡i.'
            WHERE status='running'
            """, new { now = DateTime.UtcNow });

    public static async Task InsertQualityResult(IDbConnection db, QualityResult r)
    {
        r.Id = Guid.NewGuid().ToString();
        r.CreatedAt = DateTime.UtcNow;
        await db.ExecuteAsync(
            """
            INSERT INTO quality_results
            (id, job_run_id, conversation_id, result_type, verdict, score, rule_name, evidence, explanation, suggestion, detail, ai_raw_response, created_at)
            VALUES (@Id,@JobRunId,@ConversationId,@ResultType,@Verdict,@Score,@RuleName,@Evidence,@Explanation,@Suggestion,@Detail,@AiRawResponse,@CreatedAt)
            """, r);
    }

    public static async Task<List<QualityResult>> ListQualityResults(IDbConnection db, string runId)
    {
        var rows = await db.QueryAsync<QualityResult>(
            """
            SELECT id, job_run_id AS jobRunId, conversation_id AS conversationId, result_type AS resultType, verdict, score,
                   rule_name AS ruleName, evidence, explanation, suggestion, detail, ai_raw_response AS aiRawResponse, created_at AS createdAt
            FROM quality_results WHERE job_run_id=@runId ORDER BY created_at ASC
            """, new { runId });
        return rows.AsList();
    }

    public static async Task<List<QualityResult>> ListQualityResultsByConversation(IDbConnection db, string convId)
    {
        var rows = await db.QueryAsync<QualityResult>(
            """
            SELECT id, job_run_id AS jobRunId, conversation_id AS conversationId, result_type AS resultType, verdict, score,
                   rule_name AS ruleName, evidence, explanation, suggestion, detail, ai_raw_response AS aiRawResponse, created_at AS createdAt
            FROM quality_results WHERE conversation_id=@convId ORDER BY created_at DESC
            """, new { convId });
        return rows.AsList();
    }

    public static Task EnsureCandidateProfile(IDbConnection db, string customerId, string fanpageId, string channel, string externalUserId, string facebookName) =>
        db.ExecuteAsync(
            """
            INSERT INTO candidate_profiles
                (id, customer_id, fanpage_id, channel, external_user_id, captured_date, facebook_name, full_name, created_at, updated_at)
            VALUES (@id, @customerId, @fanpageId, @channel, @externalUserId, CURRENT_DATE, @facebookName, @facebookName, @now, @now)
            ON CONFLICT (customer_id) DO UPDATE SET
                fanpage_id = EXCLUDED.fanpage_id,
                channel = EXCLUDED.channel,
                external_user_id = EXCLUDED.external_user_id,
                facebook_name = EXCLUDED.facebook_name,
                updated_at = EXCLUDED.updated_at
            """,
            new { id = Guid.NewGuid().ToString(), customerId, fanpageId, channel, externalUserId, facebookName, now = DateTime.UtcNow });

    public static Task UpdateCandidatePhone(IDbConnection db, string customerId, string phone) =>
        db.ExecuteAsync(
            """
            UPDATE candidate_profiles SET contact_phone=@phone, phone_detected=TRUE, updated_at=@now WHERE customer_id=@customerId
            """, new { customerId, phone, now = DateTime.UtcNow });

    public static Task EnsureWebhookPayloadStore(IDbConnection db) =>
        db.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS webhook_incoming_payloads (
                id UUID PRIMARY KEY,
                channel VARCHAR(32) NOT NULL,
                event_name VARCHAR(100) NOT NULL,
                external_page_id VARCHAR(255) NOT NULL,
                sender_id VARCHAR(255) NOT NULL,
                payload_json JSONB NOT NULL,
                created_at TIMESTAMPTZ NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_webhook_payloads_channel_created
                ON webhook_incoming_payloads(channel, created_at DESC);
            """
        );

    public static Task SaveWebhookPayload(IDbConnection db, string channel, string eventName, string externalPageId, string senderId, string payloadJson) =>
        db.ExecuteAsync(
            """
            INSERT INTO webhook_incoming_payloads
            (id, channel, event_name, external_page_id, sender_id, payload_json, created_at)
            VALUES (@id, @channel, @eventName, @externalPageId, @senderId, @payloadJson::jsonb, @createdAt)
            """,
            new
            {
                id = Guid.NewGuid(),
                channel,
                eventName,
                externalPageId,
                senderId,
                payloadJson,
                createdAt = DateTime.UtcNow
            });

    public static Task UpdateCandidateIdCard(IDbConnection db, string customerId, string imageUrl, IdCardInfo info) =>
        db.ExecuteAsync(
            """
            UPDATE candidate_profiles
            SET id_card_verified = TRUE,
                id_card_confidence = @Confidence,
                id_card_number = @IdCardNumber,
                full_name = CASE WHEN full_name = '' THEN @FullName ELSE full_name END,
                permanent_address = CASE WHEN permanent_address = '' THEN @PermanentAddress ELSE permanent_address END,
                current_address = CASE WHEN current_address = '' THEN @CurrentAddress ELSE current_address END,
                gender = CASE WHEN gender = '' THEN @Gender ELSE gender END,
                id_card_issue_date = CASE WHEN @IssueDate = '' THEN id_card_issue_date ELSE to_date(@IssueDate, 'YYYY-MM-DD') END,
                date_of_birth = CASE WHEN @DateOfBirth = '' THEN date_of_birth ELSE to_date(@DateOfBirth, 'YYYY-MM-DD') END,
                zalo_id_card_image_url = @imageUrl,
                id_card_extracted_json = @raw::jsonb,
                updated_at = @now
            WHERE customer_id = @customerId
            """, new
            {
                customerId,
                imageUrl,
                info.Confidence,
                info.IdCardNumber,
                info.FullName,
                info.PermanentAddress,
                info.CurrentAddress,
                info.Gender,
                info.IssueDate,
                info.DateOfBirth,
                raw = JsonSerializer.Serialize(info.Raw),
                now = DateTime.UtcNow
            });

    public static Task UpdateCustomerPhone(IDbConnection db, string customerId, string phone) =>
        db.ExecuteAsync(
            """
            UPDATE customers SET phone = CASE WHEN phone = '' THEN @phone ELSE phone END, last_seen_at=@now WHERE id=@customerId
            """, new { customerId, phone, now = DateTime.UtcNow });

    public static Task UpdateCustomerBasicInfo(IDbConnection db, string customerId, string name, string avatarUrl) =>
        db.ExecuteAsync(
            """
            UPDATE customers
            SET name = CASE
                    WHEN @name = '' THEN name
                    WHEN name = '' OR name = psid OR name = zalo_id THEN @name
                    ELSE name
                END,
                avatar_url = CASE
                    WHEN @avatarUrl = '' THEN avatar_url
                    ELSE @avatarUrl
                END,
                last_seen_at = @now
            WHERE id = @customerId
            """, new { customerId, name, avatarUrl, now = DateTime.UtcNow });

    private const string QualityJobSelect =
        """
        SELECT id, fanpage_id AS fanpageId, name, job_type AS jobType, rules_content AS rulesContent, rules_config AS rulesConfig,
               skip_conditions AS skipConditions, ai_provider AS aiProvider, ai_model AS aiModel, schedule_type AS scheduleType,
               schedule_cron AS scheduleCron, output_config AS outputConfig, active, last_run_at AS lastRunAt,
               last_run_status AS lastRunStatus, created_at AS createdAt, updated_at AS updatedAt
        FROM quality_jobs
        """;
}

