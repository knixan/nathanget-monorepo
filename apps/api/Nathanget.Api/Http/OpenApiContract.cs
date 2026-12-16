using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Nathanget.Api.Features.Auth;
using Nathanget.Api.Features.Profiles;
using Nathanget.Api.Rules;

namespace Nathanget.Api.Http;

/// <summary>
/// Lägger in gränserna från Rules/ i OpenAPI-dokumentet, så att klienternas zod-scheman
/// (packages/api-client) får samma gränser som servern. Det här beskriver bara reglerna –
/// de kontrolleras i RegistrationRules och ProfileRules.
/// </summary>
public sealed class OpenApiContract : IOpenApiDocumentTransformer
{
    /// <summary>Åldersgränsen går inte att uttrycka i OpenAPI, så den får en egen nyckel.</summary>
    public const string MinAgeExtension = "x-min-age";

    /// <summary>Gränser som inte hör till ett fält, t.ex. tider som visas i texter.</summary>
    public const string LimitsExtension = "x-limits";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Näthänget";
        document.Info.Version = "v1";
        // Adressen skiljer sig mellan miljöer; klienterna har sin egen.
        document.Servers = [];
        document.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        document.Extensions[LimitsExtension] = new JsonNodeExtension(new JsonObject
        {
            ["pendingRegistrationDays"] = UserLimits.PendingRegistrationDays,
            ["verificationEmailCooldownMinutes"] = UserLimits.VerificationEmailCooldownMinutes,
            ["passwordResetLinkMinutes"] = UserLimits.PasswordResetLinkMinutes,
            ["passwordResetEmailCooldownMinutes"] = UserLimits.PasswordResetEmailCooldownMinutes,
        });

        Describe<RegisterRequest>(document, nameof(RegisterRequest.Username), DescribeUsername);
        Describe<RegisterRequest>(document, nameof(RegisterRequest.FirstName), s =>
            s.MaxLength = UserLimits.MaxFirstNameLength);
        Describe<RegisterRequest>(document, nameof(RegisterRequest.Email), DescribeEmail);
        Describe<RegisterRequest>(document, nameof(RegisterRequest.Password), DescribeNewPassword);
        Describe<RegisterRequest>(document, nameof(RegisterRequest.BirthDate), s =>
        {
            s.Format = "date";
            s.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            s.Extensions[MinAgeExtension] = new JsonNodeExtension(UserLimits.MinAge);
        });
        Describe<RegisterRequest>(document, nameof(RegisterRequest.SexAssignedAtBirth), s =>
            s.Enum = Values(UserLimits.SexAssignedAtBirthValues));

        Describe<LoginRequest>(document, nameof(LoginRequest.Identifier), s => s.MinLength = 1);
        Describe<LoginRequest>(document, nameof(LoginRequest.Password), s => s.MinLength = 1);
        Describe<VerifyEmailRequest>(document, nameof(VerifyEmailRequest.Password), s => s.MinLength = 1);
        Describe<VerifyEmailRequest>(document, nameof(VerifyEmailRequest.Username), DescribeUsername);
        Describe<ResendVerificationRequest>(document, nameof(ResendVerificationRequest.Email), DescribeEmail);
        Describe<ForgotPasswordRequest>(document, nameof(ForgotPasswordRequest.Email), DescribeEmail);
        Describe<ResetPasswordRequest>(document, nameof(ResetPasswordRequest.Password), DescribeNewPassword);
        Describe<ChangePasswordRequest>(document, nameof(ChangePasswordRequest.CurrentPassword), s => s.MinLength = 1);
        Describe<ChangePasswordRequest>(document, nameof(ChangePasswordRequest.NewPassword), DescribeNewPassword);

        Describe<UpdateProfileRequest>(document, nameof(UpdateProfileRequest.Avatar), s =>
            s.Enum = Values(["", .. ProfileLimits.AvatarKeys]));
        Describe<UpdateProfileRequest>(document, nameof(UpdateProfileRequest.County), s =>
            s.Enum = Values(["", .. ProfileLimits.SwedishCounties]));
        Describe<UpdateProfileRequest>(document, nameof(UpdateProfileRequest.City), s =>
            s.MaxLength = ProfileLimits.MaxCityLength);
        Describe<UpdateProfileRequest>(document, nameof(UpdateProfileRequest.Bio), s =>
            s.MaxLength = ProfileLimits.MaxBioLength);
        foreach (var favorite in new[]
                 {
                     nameof(UpdateProfileRequest.FavoriteMusic),
                     nameof(UpdateProfileRequest.FavoriteMovies),
                     nameof(UpdateProfileRequest.FavoriteBooks),
                     nameof(UpdateProfileRequest.FavoriteGames),
                 })
        {
            Describe<UpdateProfileRequest>(document, favorite, s => s.MaxLength = ProfileLimits.MaxFavoriteLength);
        }
        Describe<UpdateProfileRequest>(document, nameof(UpdateProfileRequest.Interests), s =>
        {
            s.MaxItems = ProfileLimits.MaxInterests;
            var item = (OpenApiSchema)s.Items!;
            item.MinLength = 1;
            item.MaxLength = ProfileLimits.MaxInterestLength;
        });

        return Task.CompletedTask;
    }

    private static void DescribeUsername(OpenApiSchema schema)
    {
        schema.MinLength = UserLimits.MinUsernameLength;
        schema.MaxLength = UserLimits.MaxUsernameLength;
        schema.Pattern = UserLimits.UsernamePattern;
    }

    private static void DescribeNewPassword(OpenApiSchema schema)
    {
        schema.MinLength = UserLimits.MinPasswordLength;
        schema.MaxLength = UserLimits.MaxPasswordLength;
    }

    private static void DescribeEmail(OpenApiSchema schema)
    {
        schema.Format = "email";
        schema.MaxLength = UserLimits.MaxEmailLength;
    }

    private static List<JsonNode> Values(IEnumerable<string> values) => [.. values.Select(v => JsonValue.Create(v))];

    /// <summary>Kastar om typen eller fältet saknas, hellre än att tyst tappa en gräns.</summary>
    private static void Describe<T>(OpenApiDocument document, string property, Action<OpenApiSchema> describe)
    {
        var schema = document.Components!.Schemas![typeof(T).Name];
        var name = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(property);
        describe((OpenApiSchema)schema.Properties![name]);
    }
}
