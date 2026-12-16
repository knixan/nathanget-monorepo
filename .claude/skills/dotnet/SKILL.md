---
name: dotnet
description: "Kontext för C#/.NET-backenden i Näthänget (apps/api, ASP.NET Core 10, Identity, EF Core + Npgsql, xUnit v3). Use when working in apps/api, writing C#, .csproj/.slnx, EF Core migrations, ASP.NET Core Identity, SignalR, OpenAPI/api-client generation, or on any [.NET] kanban card (#48–#56)."
---

# .NET-backenden i Näthänget

## Läge (uppdatera när det ändras)

- **Migreringen är klar** (#55). `apps/api` (ASP.NET Core) är den enda backenden. Den gamla Hono-backenden finns kvar i git under taggen `v1-hono`.
- Kanban: område `[.NET]`, kort **#48–#56**. Kvar: manuellt test på telefon (#53) och #56 (inför produktion).

## Versioner

| Vad                                   | Version                         | Not                                                                                                   |
| ------------------------------------- | ------------------------------- | ----------------------------------------------------------------------------------------------------- |
| .NET / ASP.NET Core / EF Core         | **10** (LTS, stöd till 2028-11) | .NET 11 (STS) finns men används inte. Mallar och exempel på nätet kan gälla 8 eller 11 – kontrollera. |
| Npgsql.EntityFrameworkCore.PostgreSQL | samma major som EF Core (10)    |                                                                                                       |
| xUnit                                 | **v3** (`xunit.v3`)             | v2 är i underhållsläge. Många exempel på nätet är v2 – paketnamn och vissa API:er skiljer sig.        |
| PostgreSQL                            | Neon                            | Egen utvecklingsdatabas (Neon-branch), aldrig produktionens.                                          |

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
  global.json             SDK 10.x (rullar fram till senaste 10-feature band, aldrig till 11)
  Directory.Build.props   net10.0, nullable, varningar = fel – gäller alla projekt
  Directory.Packages.props alla NuGet-versioner på ett ställe – lägg aldrig Version="" i en .csproj
  package.json            dev/build/test/lint → dotnet, så att pnpm/turbo i roten kör C# också
  turbo.json              cache-outputs för build
  Nathanget.Api/
    Program.cs            konfiguration och pipeline – logik hör hemma i Features/
    Features/<Område>/    endpoints (Map<Område>Endpoints), DTO:er och logik per funktion
    Data/                 DbContext, entiteter, Migrations/
    Http/                 tvärgående webbsaker: ErrorResponse, GenericExceptionHandler,
                          SecurityHeaders, RateLimiting, CorsSettings
    Rules/                rena regler (ålder, gränser) – inga beroenden på DbContext/HttpContext
  Nathanget.Tests/        xUnit v3: enhetstester för Rules/, integrationstester för endpoints
  scripts/                update-openapi.mjs (körs av pnpm generate:api)
packages/api-client/      openapi.json + src/generated genereras (`pnpm generate:api`) – redigera aldrig för hand
```

Börja enkelt. Inför fler lager först när något faktiskt växer.

### Beslut (fattade i #48)

- **Minimal API**, inte controllers. Varje område har en `Map<Område>Endpoints(this IEndpointRouteBuilder)` i `Features/<Område>/` som anropas från `Program.cs`. Nya grupper får `.RequireRateLimiting(RateLimiting.Api)`.
- **Port 3001.** Scalar finns på `http://localhost:3001/scalar` och OpenAPI på `/openapi/v1.json`, bara i Development.
- **Felsvar** är alltid `ErrorResponse` (`{ "error": "…" }`). Oväntade fel tas om hand av `GenericExceptionHandler`.
- **Inställningar** ligger i options-klasser med DataAnnotations och `ValidateOnStart`, till exempel `ConnectionStringSettings` och `CorsSettings`.
- **Tester:** `ApiFactory` (`WebApplicationFactory<Program>`) kör i Production-läge mot en databas som inte går att nå. Tester som behöver en riktig databas använder `DatabaseApiFactory` (Testcontainers, kräver Docker) via `[Collection(DatabaseCollection.Name)]`. Containern delas, så varje test skapar egna användare med `TestUser.New()` och en egen `CreateBrowser()` (egna cookies och egen IP för rate limiting).

### Beslut (fattade i #49–#53)

- **Validering är rena funktioner i `Rules/`** (`RegistrationRules.TryValidate`), varken inbyggd validering eller FluentValidation. Skäl: input ska trimmas _innan_ den kontrolleras, bara första felet ska ut, och reglerna går att testa utan webbserver.
- **Obligatoriska fält** i en DTO är icke-nullable. `RespectRequiredConstructorParameters` och `RespectNullableAnnotations` gör att saknade fält ger 400 `"Ogiltig förfrågan"`, och att OpenAPI-dokumentet stämmer.
- **Gränser i OpenAPI** läggs in av `Http/OpenApiContract.cs` från konstanterna i `Rules/`. Lägg till nya gränser där, annars når de inte klienterna.
- **Egna auth-endpoints**, inte `MapIdentityApi` (tar bara e-post och lösenord) och inte `PasswordSignInAsync` (svarar "ej verifierad" innan lösenordet kontrollerats).
- **Cookie för webben, token för mobilen**, samma endpoints. Schemat `CookieOrToken` väljer på `Authorization`-headern. `/auth/login` ger cookie, `/auth/token` ger tokens. Access-token 15 min, refresh-token 14 dagar, utan lista på servern: de återkallas genom att byta `SecurityStamp`.
- **Kontot skapas först när e-posten bekräftas** (#58). Innan dess är det en rad i `PendingRegistrations`, en per adress. Bekräftelsen kräver länken och lösenordet från registreringen. Kontrollera aldrig i en öppen endpoint om en adress har ett konto: lägg adressen i `AccountEmailQueue` och låt `AccountEmails` välja mejl efter svaret. `AuthTests` jämför databasanropen för känd och okänd adress.
- **Glömt lösenord** (#59) använder Identitys `DataProtectorTokenProvider` (token med tid, id och `SecurityStamp`, så den gäller en gång), inpackad av `PasswordResetLink`. Samma kö som registreringen (`AccountEmailKind.PasswordReset`), och bara konton får mejl. Identitys token använder systemklockan, inte `TimeProvider`.
- **Verifieringslänken går till webben**, som gör en `POST`. Inga `GET`-anrop ändrar något, vilket också krävs för att `SameSite` ska räcka mot CSRF.
- **Mejl skickas via `EmailQueue`** i bakgrunden, så att svarstiden inte avslöjar om ett konto finns. Utan `Email:User` i Development skrivs mejlet i terminalen.
- **Tomma felsvar** (401, 404 …) får sin text av `UseErrorResponses`.

## Domänreglerna i C#

Samma regler som i `AGENTS.md` § Domänregler, översatta:

- **Servern har sista ordet.** Varje skrivning valideras på servern. Ogiltig input ger 400 med första felmeddelandet som `{ "error": "…" }`.
- **Användar-id kommer från inloggningen**, alltså `principal.GetUserId()` (`Features/Auth/CurrentUser.cs`). Det tas aldrig från body, query eller route.
- **Lämna aldrig ut mer än nödvändigt.** Projicera med `.Select(u => new XxxDto(...))` och returnera **aldrig** en entitet eller `IdentityUser`, eftersom den innehåller `PasswordHash`, `SecurityStamp` och `Email`. Andra användare får aldrig se e-post, exakt födelsedatum (bara ålder) eller en enskild användares närvaro (se `AGENTS.md`). Skriv ett integrationstest som visar att fälten inte finns i svaret.
- **Åldersgränsen** (`MinAge` = 13) och övriga gränser finns på **ett** ställe i C#, och klienterna får dem via genererad kod. Åldern räknas på kalenderdatum med `DateOnly`, och "idag" kommer från `TimeProvider` så att det går att testa. Ändra den aldrig utan att användaren ber om det.
- **Rena regler** i `Rules/` får inte bero på `DbContext`, `HttpContext`, konfiguration eller nätverk. Då kan de testas med vanliga enhetstester.
- **Fel läcker aldrig ut.** `UseExceptionHandler` svarar `"Något gick fel"`. `DeveloperExceptionPage` används bara i Development, och `ex.Message` skickas aldrig till klienten.
- **Rate limiting** (`AddRateLimiter` + `RequireRateLimiting`) läggs på varje ny grupp av endpoints, särskilt auth.
- **Hemligheter** ligger i `dotnet user-secrets` i dev och i miljövariabler i produktion, aldrig i `appsettings*.json`. Nya inställningar läggs i en options-klass som valideras vid start (`ValidateOnStart`) och dokumenteras i README.
- **Planerat enligt kanban gäller oförändrat:** hård separation mellan minderåriga och vuxna i backend, ingen kontaktväg mellan vuxna och minderåriga, inga externa länkar, inga synliga metrics och färdiga avatarer. **SignalR-grupper är ingen säkerhetsgräns.** Behörigheten kontrolleras på servern i hubben vid varje anslutning till en grupp och vid varje meddelande, med samma regler som REST-endpointsen.

## Databas

- `dotnet ef migrations add <Namn> --project Nathanget.Api -o Data/Migrations` skapar en migrering, och `dotnet ef database update` kör den. Kräver `dotnet tool install --global dotnet-ef`.
- Säg till innan en migrering raderar eller ändrar data. `dotnet ef database drop` och liknande kräver uttryckligt godkännande i ett nytt meddelande.
- Inga befintliga användare migreras från Better Auth (utvecklingsfas). Identity-tabellerna skapas i den nya utvecklingsdatabasen.

## Kommandon

Kör från `apps/api` (eller via `pnpm --filter` när `package.json` finns):

```bash
dotnet build Nathanget.slnx
dotnet test --solution Nathanget.slnx # MTP-läge (se nedan) – --solution måste anges
dotnet format Nathanget.slnx          # verify: --verify-no-changes
dotnet run --project Nathanget.Api    # port 3001
dotnet user-secrets set "ConnectionStrings:Default" "<...>" --project Nathanget.Api
```

Fallgropar som redan är lösta. Ändra dem inte utan anledning:

- **Testerna körs med Microsoft Testing Platform (MTP), inte VSTest.** xUnit v3 4.x kräver det på .NET 10 SDK. Det slås på med `"test": { "runner": "Microsoft.Testing.Platform" }` i `apps/api/global.json`. Lägg därför inte till `Microsoft.NET.Test.Sdk` eller `xunit.runner.visualstudio`. Exempel på nätet som använder `dotnet test MySolution.sln` gäller VSTest.
- **Turbo kör i strikt env-läge.** Utan `passThroughEnv` (`APPDATA`, `USERPROFILE` …) i `apps/api/turbo.json` når NuGet inte api.nuget.org. Behöver ett dotnet-kommando en ny miljövariabel via turbo, lägg till den där.
- **`test` och `lint` körs efter `build`** (dependsOn), eftersom två samtidiga dotnet-processer på samma `obj/` krockar.
- **`NU1900`** (sårbarhetslistan kunde inte hämtas, till exempel offline) är en varning, inte ett fel. NU1901–1904 (kända sårbarheter) stoppar bygget.

Lokalt finns .NET SDK 10.0.201. Senaste SDK i 10-serien är nyare (10.0.4xx) och bör installeras för säkerhetsfixar.

Hooken `formatera-och-linta.mjs` rättar indrag och blanksteg i `.cs`-filer. Den fulla kontrollen tar för lång tid per fil – kör `dotnet format` innan du säger att något är klart.

## Klart betyder (för C#-ändringar)

1. `dotnet format --verify-no-changes`, `dotnet build` (utan varningar som rör null) och `dotnet test` går igenom. Om du ändrat klienterna gäller även JS-kontrollerna i `AGENTS.md`.
2. Nya regler har tester: enhetstester för `Rules/`, integrationstester för behörighet och för vad som lämnas ut.
3. Har kontraktet ändrats är `pnpm generate:api` körd och resultatet med i ändringen.
4. Kanban är uppdaterad och commit-meddelandet nämner kortet (`Del av #48` / `Closes #48`).
5. Lärande-blocket roterar även mellan C#, ASP.NET Core, EF Core, Identity och xUnit.
