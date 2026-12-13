using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Nathanget.Tests;

public class OpenApiTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OpenApi_dokumentet_och_Scalar_är_avstängda_i_produktion()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var openApi = await client.GetAsync("/openapi/v1.json", Ct);
        var scalar = await client.GetAsync("/scalar", Ct);

        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, scalar.StatusCode);
    }

    /// <summary>
    /// packages/api-client/openapi.json är källan till klienternas typer och zod-scheman.
    /// Har kontraktet ändrats: kör <c>pnpm generate:api</c> i repo-roten och checka in resultatet.
    /// </summary>
    [Fact]
    public async Task Incheckat_OpenApi_dokument_stämmer_med_koden()
    {
        await using var factory = new DevelopmentApiFactory();
        var json = await factory.CreateClient().GetStringAsync("/openapi/v1.json", Ct);
        var current = Normalize(json);
        var path = Path.GetFullPath(
            Path.Combine(Path.GetDirectoryName(ThisFile())!, "../../../packages/api-client/openapi.json"));

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
        {
            await File.WriteAllTextAsync(path, current, Ct);
            return;
        }

        var saved = File.Exists(path) ? Normalize(await File.ReadAllTextAsync(path, Ct)) : "";
        Assert.True(
            current == saved,
            "packages/api-client/openapi.json är inaktuell. Kör `pnpm generate:api` i repo-roten.");
    }

    /// <summary>Bara innehållet jämförs, inte formatering (Prettier) eller radslut.</summary>
    private static string Normalize(string json) => JsonSerializer.Serialize(
        JsonSerializer.Deserialize<JsonElement>(json),
        new JsonSerializerOptions
        {
            WriteIndented = true,
            NewLine = "\n",
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }) + "\n";

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
