using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using ChatBotPegatron.BL;
using ChatBotPegatron.DL;
using ChatBotPegatron.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddControllers();

var config = builder.Configuration.GetSection("AppConfig").Get<AppConfig>() ?? new AppConfig();
builder.Services.AddSingleton(config);
builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(config.PostgresDsn).Build());
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromMinutes(2) });

builder.Services.AddSingleton<AuthService>();
builder.Services.AddScoped<IAuthDL, AuthDL>();
builder.Services.AddScoped<IFanpageDL, FanpageDL>();
builder.Services.AddScoped<ICustomerDL, CustomerDL>();
builder.Services.AddScoped<IConversationDL, ConversationDL>();
builder.Services.AddScoped<IMessageDL, MessageDL>();
builder.Services.AddScoped<ILeadDL, LeadDL>();
builder.Services.AddScoped<IMediaDL, MediaDL>();
builder.Services.AddScoped<IStatsDL, StatsDL>();
builder.Services.AddScoped<IQualityDL, QualityDL>();
builder.Services.AddScoped<ICandidateProfileDL, CandidateProfileDL>();
builder.Services.AddScoped<IWebhookDL, WebhookDL>();
builder.Services.AddScoped<IInternalDL, InternalDL>();

builder.Services.AddScoped<IAuthBL, AuthBL>();
builder.Services.AddScoped<IFanpageBL, FanpageBL>();
builder.Services.AddScoped<ICustomerBL, CustomerBL>();
builder.Services.AddScoped<IConversationBL, ConversationBL>();
builder.Services.AddScoped<ILeadBL, LeadBL>();
builder.Services.AddScoped<IMediaBL, MediaBL>();
builder.Services.AddScoped<IStatsBL, StatsBL>();
builder.Services.AddScoped<IQualityBL, QualityBL>();
builder.Services.AddScoped<IInternalBL, InternalBL>();
builder.Services.AddScoped<IWebhookBL, WebhookBL>();
builder.Services.AddScoped<IChatPromptBuilder, ChatPromptBuilder>();

builder.Services.AddScoped<JwtAuthorizeFilter>();
builder.Services.AddScoped<InternalApiKeyActionFilter>();

builder.Services.AddSingleton<QualityAnalyzer>();
builder.Services.AddSingleton<QualityScheduler>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<QualityScheduler>());

builder.Services.AddCors(options =>
{
    var origins = config.CorsOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(origins.Length > 0 ? origins : ["http://localhost:5400"])
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
            .WithHeaders("Accept", "Authorization", "Content-Type")
            .AllowCredentials();
    });
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var webhookDL = scope.ServiceProvider.GetRequiredService<IWebhookDL>();
    var conversationDL = scope.ServiceProvider.GetRequiredService<IConversationDL>();
    await webhookDL.EnsureWebhookPayloadStore();
    await conversationDL.EnsureSummaryStore(CancellationToken.None);
}

app.UseCors();

app.MapGet("/health", () => Results.Json(new { status = "ok" }));
app.MapControllers();

app.Logger.LogInformation("social-service listening on :{Port}", config.Port);
app.Run($"http://0.0.0.0:{config.Port}");
