using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Health;
using Nathanget.Api.Http;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- Inställningar (valideras vid start – saknas något kraschar appen direkt) ---
builder.Services.AddOptions<ConnectionStringSettings>()
    .Bind(builder.Configuration.GetSection(ConnectionStringSettings.Section))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<CorsSettings>()
    .Bind(builder.Configuration.GetSection(CorsSettings.Section))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Samma gräns som Hono-backenden (bodyLimit 100 kB).
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 100 * 1024);

// --- Databas ---
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseNpgsql(sp.GetRequiredService<IOptions<ConnectionStringSettings>>().Value.Default));

// --- Fel, CORS, rate limiting, OpenAPI ---
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GenericExceptionHandler>();
builder.Services.AddCors();
builder.Services.AddApiRateLimiting();
builder.Services.AddOpenApi();

var app = builder.Build();

// Läcker aldrig interna fel till klienten (svarar "Något gick fel").
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseSecurityHeaders();

var cors = app.Services.GetRequiredService<IOptions<CorsSettings>>().Value;
app.UseCors(p => p.WithOrigins(cors.Origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    // http://localhost:3002/openapi/v1.json och http://localhost:3002/scalar
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthEndpoints();

app.Run();

/// <summary>Synlig för integrationstester (WebApplicationFactory).</summary>
public partial class Program;
