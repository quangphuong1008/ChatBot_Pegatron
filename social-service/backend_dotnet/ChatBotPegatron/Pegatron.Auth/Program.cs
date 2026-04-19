using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Pegatron.Auth.BL;
using Pegatron.Auth.DL;
using Pegatron.Auth.Infrastructure;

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

builder.Services.AddScoped<ISsoDL, SsoDL>();
builder.Services.AddScoped<ISsoBL, SsoBL>();

builder.Services.AddCors(options =>
{
    var origins = config.CorsOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(origins.Length > 0 ? origins : ["http://localhost:5400"])
            .WithMethods("GET", "POST", "OPTIONS")
            .WithHeaders("Accept", "Content-Type")
            .AllowCredentials();
    });
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dl = scope.ServiceProvider.GetRequiredService<ISsoDL>();
    await dl.RunMigrationsAndSeed();
}

app.UseCors();
app.MapControllers();

app.Logger.LogInformation("pegatron-auth listening on :{Port}", config.Port);
app.Run($"http://0.0.0.0:{config.Port}");
