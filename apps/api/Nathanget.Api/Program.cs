using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nathanget.Api.Data;
using Nathanget.Api.Features.Auth;
using Nathanget.Api.Features.Email;
using Nathanget.Api.Features.Health;
using Nathanget.Api.Features.Profiles;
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

// API:t tar bara emot JSON, så 100 kB räcker gott. Större anrop nekas (413).
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 100 * 1024);

// --- Databas ---
builder.Services.AddDbContext<AppDbContext>((sp, o) =>
    o.UseNpgsql(sp.GetRequiredService<IOptions<ConnectionStringSettings>>().Value.Default));

// --- Konton och mejl ---
builder.Services.AddAuth(builder.Configuration, builder.Environment);
builder.Services.AddEmail(builder.Configuration, builder.Environment);

// --- Fel, CORS, rate limiting, OpenAPI ---
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GenericExceptionHandler>();
// Även i produktion, så att trasig JSON får { error } i stället för ett tomt svar.
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    // Typerna i C# gäller även för inkommande JSON: ett obligatoriskt fält måste finnas och
    // får inte vara null, och tal skickas som tal. Samma sak står då i OpenAPI-dokumentet.
    o.SerializerOptions.RespectNullableAnnotations = true;
    o.SerializerOptions.RespectRequiredConstructorParameters = true;
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddCors();
builder.Services.AddApiRateLimiting();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<OpenApiContract>());

var app = builder.Build();

// Läcker aldrig interna fel till klienten (svarar "Något gick fel").
app.UseExceptionHandler();
app.UseErrorResponses();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseSecurityHeaders();

var cors = app.Services.GetRequiredService<IOptions<CorsSettings>>().Value;
app.UseCors(p => p.WithOrigins(cors.Origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    // http://localhost:3001/openapi/v1.json och http://localhost:3001/scalar
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapProfileEndpoints();

app.Run();

/// <summary>Synlig för integrationstester (WebApplicationFactory).</summary>
public partial class Program;
