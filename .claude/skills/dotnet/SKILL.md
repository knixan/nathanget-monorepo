---
name: dotnet
description: "Kontext för C#/.NET-backenden i Näthänget (apps/api, ASP.NET Core 10, Identity, EF Core + Npgsql, xUnit v3) och migreringen från Hono. Use when working in apps/api, writing C#, .csproj/.slnx, EF Core migrations, ASP.NET Core Identity, SignalR, OpenAPI/api-client generation, or on any [.NET] kanban card (#48–#55)."
---

# .NET-backenden i Näthänget

## Läge (uppdatera när det ändras)

- **Migrering pågår.** `apps/backend` (Hono, Better Auth, Prisma) är fortfarande den som körs. `apps/api` (ASP.NET Core) byggs på branchen `dotnet-backend`.
- Kanban: område `[.NET]`, kort **#48–#55** i ordning. #48–#50 är ett avgränsat försök, och efter #50 beslutar användaren om migreringen ska fortsätta.
- **Bygg inte nya funktioner i Hono-backenden** (Flaskpost, Vänner, Säkerhet …) medan migreringen pågår. De skulle behöva skrivas två gånger. Fråga användaren om ett sådant kort dyker upp.
- `AGENTS.md` beskriver fortfarande Hono-stacken. Domänreglerna där gäller oförändrat, och här nedan står hur de ser ut i C#. AGENTS.md skrivs om i #54.

## Versioner

| Vad                                   | Version                         | Not                                                                                                   |
| ------------------------------------- | ------------------------------- | ----------------------------------------------------------------------------------------------------- |
| .NET / ASP.NET Core / EF Core         | **10** (LTS, stöd till 2028-11) | .NET 11 (STS) finns men används inte. Mallar och exempel på nätet kan gälla 8 eller 11 – kontrollera. |
| Npgsql.EntityFrameworkCore.PostgreSQL | samma major som EF Core (10)    |                                                                                                       |
| xUnit                                 | **v3** (`xunit.v3`)             | v2 är i underhållsläge. Många exempel på nätet är v2 – paketnamn och vissa API:er skiljer sig.        |
| PostgreSQL                            | Neon, som idag                  | Egen utvecklingsdatabas (Neon-branch) för migreringen – rör inte befintlig data.                      |

## Dokumentation – gissa inte

Microsoft Learn har **ingen `llms.txt`**. Hämta den enskilda sidan du behöver och lägg alltid till `?view=aspnetcore-10.0` på ASP.NET Core-sidor, annars kan du få en annan version.

| Ämne                                                | Sida                                                                                                                  |
| --------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| Nytt i ASP.NET Core 10                              | https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10.0?view=aspnetcore-10.0                      |
| Minimal API                                         | https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0                          |
| Identity                                            | https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0                   |
| Identity för SPA (`MapIdentityApi`, cookies/tokens) | https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0 |
| Rate limiting                                       | https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0                             |
| OpenAPI                                             | https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-10.0                      |
| Integrationstester (`WebApplicationFactory`)        | https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0                             |
| Hemligheter i dev (user-secrets)                    | https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0                               |
| SignalR                                             | https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction?view=aspnetcore-10.0                               |
| EF Core                                             | https://learn.microsoft.com/en-us/ef/core/                                                                            |
| EF Core-migreringar                                 | https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/                                                |
| Npgsql EF Core-provider                             | https://www.npgsql.org/efcore/                                                                                        |
| xUnit v3                                            | https://xunit.net/docs/getting-started/v3/getting-started                                                             |

Slå alltid upp auth, databas och säkerhet. Det gäller särskilt Identity: de färdiga endpointsen från `MapIdentityApi` tar bara `email` + `password` vid registrering, så registrering med födelsedatum, användarnamn och åldersgräns behöver en egen endpoint.

## Struktur

```
apps/api/
  Nathanget.slnx
  package.json            dev/build/test → dotnet, så att pnpm/turbo i roten kör C# också
  Nathanget.Api/
    Program.cs
    Features/<Område>/    endpoints, DTO:er och logik per funktion (Profiles, Auth, …)
    Data/                 DbContext, entiteter, Migrations/
    Rules/                rena regler (ålder, gränser) – inga beroenden på DbContext/HttpContext
  Nathanget.Tests/        xUnit v3: enhetstester för Rules/, integrationstester för endpoints
packages/api-client/      genereras från OpenAPI (#51) – redigera aldrig för hand
```

Börja enkelt, med `Features/`, `Data/` och `Rules/`. Inför fler lager först när något faktiskt växer. Öppna beslut som fattas i #48 (skriv in dem här när de är fattade): minimal API eller controllers, inbyggd validering eller FluentValidation.

## Domänreglerna i C#

Samma regler som i `AGENTS.md` § Domänregler, översatta:

- **Servern har sista ordet.** Varje skrivning valideras på servern. Ogiltig input ger 400 med första felmeddelandet som `{ "error": "…" }` (samma form som Hono, så att klienterna fungerar oförändrade).
- **Användar-id kommer från inloggningen**, alltså `ClaimsPrincipal` (`UserManager.GetUserId(user)` eller `ClaimTypes.NameIdentifier`). Det tas aldrig från body, query eller route.
- **Lämna aldrig ut mer än nödvändigt.** Projicera med `.Select(u => new XxxDto(...))` och returnera **aldrig** en entitet eller `IdentityUser`, eftersom den innehåller `PasswordHash`, `SecurityStamp` och `Email`. Andra användare får aldrig se e-post, exakt födelsedatum (bara ålder) eller kön vid födseln. Skriv ett integrationstest som visar att fälten inte finns i svaret.
- **Åldersgränsen** (`MinAge` = 13) och övriga gränser finns på **ett** ställe i C#, och klienterna får dem via genererad kod. Åldern räknas på kalenderdatum med `DateOnly`, och "idag" kommer från `TimeProvider` så att det går att testa. Ändra den aldrig utan att användaren ber om det.
- **Rena regler** i `Rules/` får inte bero på `DbContext`, `HttpContext`, konfiguration eller nätverk. Då kan de testas med vanliga enhetstester.
- **Fel läcker aldrig ut.** `UseExceptionHandler` svarar `"Något gick fel"`. `DeveloperExceptionPage` används bara i Development, och `ex.Message` skickas aldrig till klienten.
- **Rate limiting** (`AddRateLimiter` + `RequireRateLimiting`) läggs på varje ny grupp av endpoints, särskilt auth.
- **Hemligheter** ligger i `dotnet user-secrets` i dev och i miljövariabler i produktion, aldrig i `appsettings*.json`. Nya inställningar läggs i en options-klass som valideras vid start (`ValidateOnStart`) och dokumenteras i README.
- **Planerat enligt kanban gäller oförändrat:** hård separation mellan minderåriga och vuxna i backend, ingen kontaktväg mellan vuxna och minderåriga, inga externa länkar, inga synliga metrics och färdiga avatarer. **SignalR-grupper är ingen säkerhetsgräns.** Behörigheten kontrolleras på servern i hubben vid varje anslutning till en grupp och vid varje meddelande, med samma regler som REST-endpointsen.

## Databas

- `dotnet ef migrations add <Namn>` skapar en migrering, och `dotnet ef database update` kör den. Kräver `dotnet tool install --global dotnet-ef`.
- Säg till innan en migrering raderar eller ändrar data. `dotnet ef database drop` och liknande kräver uttryckligt godkännande i ett nytt meddelande, precis som `prisma migrate reset`.
- Inga befintliga användare migreras från Better Auth (utvecklingsfas). Identity-tabellerna skapas i den nya utvecklingsdatabasen.

## Kommandon

Kör från `apps/api` (eller via `pnpm --filter` när `package.json` finns):

```bash
dotnet build
dotnet test
dotnet format                         # verify: dotnet format --verify-no-changes
dotnet run --project Nathanget.Api    # port 3001, så att webbens Vite-proxy fungerar
dotnet user-secrets set "ConnectionStrings:Default" "<...>" --project Nathanget.Api
```

Lokalt finns .NET SDK 10.0.201. Senaste SDK i 10-serien är nyare (10.0.4xx) och bör installeras för säkerhetsfixar.

Hooken `formatera-och-linta.mjs` hanterar ännu inte `.cs` (Prettier hoppar över dem). Kör `dotnet format` innan du säger att något är klart, tills #54 är gjort.

## Klart betyder (för C#-ändringar)

1. `dotnet format --verify-no-changes`, `dotnet build` (utan varningar som rör null) och `dotnet test` går igenom. Om du ändrat klienterna gäller även JS-kontrollerna i `AGENTS.md`.
2. Nya regler har tester: enhetstester för `Rules/`, integrationstester för behörighet och för vad som lämnas ut.
3. Kanban är uppdaterad och commit-meddelandet nämner kortet (`Del av #48` / `Closes #48`).
4. Lärande-blocket roterar även mellan C#, ASP.NET Core, EF Core, Identity och xUnit.
