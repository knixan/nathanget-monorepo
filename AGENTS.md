# Regler för AI-agenter i det här repot

Skriv på **svenska**: UI-texter, kommentarer, felmeddelanden, kanban-kort och commit-meddelanden. Variabel- och funktionsnamn är på engelska (som i koden runt omkring), testnamn och testdata på svenska.

## Vad är Näthänget?

Ett socialt nätverk för unga (från **13 år**). Säkerhet för minderåriga går före funktioner – se Domänregler.

| Del                      | Teknik                                                                               |
| ------------------------ | ------------------------------------------------------------------------------------ |
| `apps/api`               | ASP.NET Core 10 (Minimal API), Identity, EF Core + Npgsql (PostgreSQL/Neon), MailKit |
| `apps/web`               | Vite, React 19, TanStack Router + Query, Tailwind v4, shadcn, oxlint                 |
| `apps/mobile`            | Expo 57 (React Native), expo-router – **läs `apps/mobile/AGENTS.md`**                |
| `packages/api-client`    | typer, zod-scheman och gränser som **genereras från C#**, plus delad klientkod       |
| `packages/design-tokens` | färger, rundningar och typsnitt för web och mobil                                    |

Arbetar du i C# eller i `apps/api` – läs skillen `.claude/skills/dotnet` först (struktur, beslut, fallgropar och dokumentationslänkar).

### Gör så här

- **Validering, gränser och konstanter** skrivs på ett ställe: C# i `apps/api/Nathanget.Api/Rules/`. De beskrivs för klienterna i `Http/OpenApiContract.cs` och kommer till web och mobil med `pnpm generate:api`. Skriv aldrig in en gräns (t.ex. `MIN_AGE`, `MAX_BIO_LENGTH`) i en klient – importera den från `@nathanget/api-client`.
- **Ändrat API-kontrakt** (endpoint, DTO eller gräns) → kör `pnpm generate:api` och ta med `packages/api-client/openapi.json` och `src/generated` i committen. Redigera dem aldrig för hand – testerna stoppar inaktuell kod.
- **Formulärens scheman** (bekräfta lösenord, trimning) → `packages/api-client/src/forms.ts`, ovanpå de genererade. Svenska feltexter → `messages.ts`, samma texter som i `Rules/`.
- **Färger, rundningar och typsnitt** → `packages/design-tokens/src/index.ts`, kör sedan `pnpm --filter @nathanget/design-tokens generate`. Hårdkoda aldrig en färg i en app och redigera aldrig `theme.css` (genereras). Komponenter delas inte: webben använder shadcn, mobilen `StyleSheet` och `constants/theme.ts`.
- **Ny endpoint** → `apps/api/Nathanget.Api/Features/<Område>/`, med `RequireAuthorization()` (eller ett medvetet `AllowAnonymous()`) och `RequireRateLimiting(...)`. `EndpointSecurityTests` stoppar den som glömmer.
- **Rena regler** (utan databas, konfiguration eller nätverk) → `Rules/`, med enhetstester.
- **Ny sida i webben** → `apps/web/src/routes/`. Sidor som kräver inloggning läggs under `routes/_authed/`. `routeTree.gen.ts` genereras – redigera den aldrig.
- **API-anrop** går via `request` i `apps/web/src/lib/api.ts` (cookie, proxas `/api` → backend) respektive `apps/mobile/src/lib/auth-client.ts` (token). In- och utloggning går via `lib/auth-client.ts` i varje app.

## Arbetsflöde, skills och granskare

Ett kanban-kort som ändrar API:t, webben eller mobilen följer `/arbetsflode`: sex steg med en grind per steg. Säg vilket steg du är på och hoppa inte över en grind.

| Skill                 | När                                                                                                     |
| --------------------- | ------------------------------------------------------------------------------------------------------- |
| `/arbetsflode`        | I början av varje uppgift som ändrar apparna. Styr stegen nedan.                                        |
| `/grill-me`           | Steg 2: frågor tills planen är tydlig. Också för lösa idéer.                                            |
| `/granska-i-appen`    | Steg 4: prova i webbläsaren mot en tillfällig databas, med skärmbilder.                                 |
| `/granska-mot-planen` | Steg 5: **startas bara av användaren**. Kör `plan-granskare` och `regel-granskare` i `.claude/agents/`. |
| `/granska-kritiskt`   | Steg 6: trygghet för minderåriga, säkerhet, API-kontraktet, UI och data.                                |
| `/kanban`             | Visa tavlan, föreslå nästa kort, flytta och skapa kort.                                                 |
| `/quiz`               | Repetition ur lärloggen (privat, ligger inte i git).                                                    |

Reglerna står här i `AGENTS.md`. Skillsen beskriver hur man jobbar och hänvisar hit: skriv aldrig samma regel på två ställen.

## Domänregler (påverkar säkerhet för minderåriga)

- **Servern har sista ordet.** Klientvalidering går att kringgå. Varje skrivning valideras på servern av en regel i `Rules/` (400 med första felet som `{ "error": "…" }`).
- **Användar-id kommer alltid från inloggningen** (`principal.GetUserId()`), aldrig från body, query eller URL.
- **Lämna aldrig ut mer än nödvändigt.** Projicera med `.Select(u => new XxxResponse(...))` – returnera aldrig entiteten `AppUser` (den innehåller lösenordshash och e-post). Andra användare får aldrig se e-post eller exakt födelsedatum (bara ålder). Kön (`SexAssignedAtBirth`, "tjej" eller "kille") får visas för andra – det finns inga andra kön eller identifieringar. Ett test kontrollerar exakt vilka fält som finns i svaret.
- **Närvaro lämnas bara ut som en summa per plats** (t.ex. "23 online just nu" på Torget). En enskild användares närvaro syns aldrig: inte "online nu", inte "senast online", inte var någon befinner sig och inte "… kom in i chatten".
- **Avslöja inte vem som har konto.** Registrering, ny verifieringslänk och inloggning svarar likadant oavsett om e-postadressen finns.
- **Åldersgränsen** är `UserLimits.MinAge` och räknas bara på kalenderdatum (`Age.Calculate`). Ändra den aldrig utan att användaren ber om det.
- **Planerat enligt kanban – bygg inte emot det:** hård separation mellan minderåriga och vuxna på 18-årsdagen (i backend, inte som en inställning – #22), åldersband 13–15 / 16–17 räknade på födelseår (#23), ingen kontaktväg mellan vuxna och minderåriga, inga externa länkar/handles, inga synliga metrics (likes, följare, antal vänner), färdiga avatarer i stället för bilduppladdning.
- **Fel läcker aldrig ut.** `GenericExceptionHandler` svarar `"Något gick fel"` – skicka aldrig `ex.Message` till klienten.
- **Hemligheter** ligger i `dotnet user-secrets` lokalt och i miljövariabler i produktion, aldrig i `appsettings*.json`. Nya inställningar får en options-klass med `ValidateOnStart` och dokumenteras i README. Web och mobil har inga hemligheter: allt i `EXPO_PUBLIC_*` och Vites bundle är publikt.

## Dokumentation – gissa inte

Versionerna är nyare än det du lärt dig. Slå upp i dokumentationen innan du använder ett API du är osäker på, och **alltid** när det gäller auth, databas eller säkerhet.

- **`llms.txt` är en innehållsförteckning.** Hämta den, hitta rätt sida och hämta bara den sidan (oftast finns en `.md`-version). Hämta aldrig `llms-full.txt` – den är hundratals KB och fyller sammanhanget med sådant som inte behövs.
- **Kolla versionen.** Dokumentationen beskriver oftast senaste versionen. Stämmer den inte med tabellen – leta efter en versionerad sida eller säg till.

Sorterat efter hur mycket biblioteket används i projektet:

| Bibliotek    | Version | Används i               | Dokumentation                                                                                              |
| ------------ | ------- | ----------------------- | ---------------------------------------------------------------------------------------------------------- |
| .NET         | 10 LTS  | api                     | Ingen llms.txt – sidlänkar per ämne i `.claude/skills/dotnet/SKILL.md` (lägg till `?view=aspnetcore-10.0`) |
| zod          | 4       | api-client, web, mobile | https://zod.dev/llms.txt                                                                                   |
| Orval        | 8       | api-client              | https://orval.dev/llms.txt                                                                                 |
| React Native | 0.86    | mobile                  | https://reactnative.dev/llms.txt                                                                           |
| Expo         | 57      | mobile                  | https://docs.expo.dev/llms.txt + https://docs.expo.dev/versions/v57.0.0/ och `apps/mobile/AGENTS.md`       |
| TanStack     | –       | web, mobile             | https://tanstack.com/llms.txt (Router 1.170 i web, Query 5 i web och mobile)                               |
| shadcn/ui    | –       | web                     | https://ui.shadcn.com/llms.txt                                                                             |
| Vite         | 8       | web                     | https://vite.dev/llms.txt                                                                                  |
| Tailwind CSS | 4       | web                     | https://tailwindcss.com/docs (ingen llms.txt)                                                              |
| MailKit      | 5       | api                     | https://github.com/jstedfast/MailKit (5.0 skiljer sig från 4 – se PortingGuide.md)                         |
| Vitest       | 4       | packages                | https://vitest.dev/llms.txt                                                                                |
| Turborepo    | 2       | repo                    | https://turborepo.com/llms.txt                                                                             |

## Kommandon

Kör från **repo-roten**.

```bash
pnpm dev                     # alla appar (api 3001, web 5173, expo 8081)
pnpm --filter @nathanget/web dev
pnpm --filter @nathanget/api dev
pnpm generate:api            # efter ändrat API-kontrakt: C# → openapi.json → zod och typer
pnpm typecheck               # obs: typecheck, inte type-check
pnpm lint                    # oxlint (web), eslint (mobile), dotnet format (api)
pnpm test                    # vitest och xUnit – databastesterna kräver att Docker är igång
pnpm format                  # Prettier (inte C#); C#: dotnet format i apps/api
pnpm build
```

Databas (kör från `apps/api`): se Databas nedan.

## Klart betyder

1. `pnpm format:check`, `pnpm typecheck`, `pnpm lint` och `pnpm test` går igenom. Filer du ändrar formateras och lintas automatiskt av hooken – kör `pnpm format` (och `dotnet format` i `apps/api`) om du skapat filer på annat sätt. Kör `pnpm build` vid ändringar i konfig, beroenden eller `api-client`.
2. Nya eller ändrade regler (validering, åldersgränser, behörighet, vad som lämnas ut) har tester i `apps/api/Nathanget.Tests`: enhetstester för `Rules/`, integrationstester för behörighet och för vad som lämnas ut. Delad klientkod testas i `packages/api-client`.
3. Ändringar i UI: säg tydligt vad du **inte** har kunnat testa (t.ex. inloggade sidor, mobilappen på telefon).
4. Kanban är uppdaterad (se nedan).
5. Du har skrivit ett commit-meddelande.
6. Du har avslutat med ett "Lär dig"-block (se nedan), om uppgiften var större än en småfix.

## Lärande

Användaren vill fräscha upp och fördjupa sina kunskaper medan hen bygger – inte bara få koden skriven. Avsluta därför varje **större** uppgift (ny funktion, buggfix med en lärdom, säkerhet, databas, arkitektur) med ett kort block, **efter** sammanfattning och commit-meddelande:

```
**Lär dig: <ämne>**
**Fakta:** en sak från koden du just skrev, med länk till filen/raden.
**Varför:** varför man gör så – och vad som händer om man inte gör det.
**Frågor:**
1. en fråga om just den här koden (förstå, förutsäga eller hitta i koden),
2. en fråga till – gärna en vanlig intervjufråga inom samma ämne.
```

- **Max ca 10 rader och 2 frågor.** Hoppa över för småfix (stavfel, formatering, kanban, konfig utan lärdom).
- **Utgå från det som just byggdes**, inte allmänna övningar. Rotera ämnen: TypeScript, React, TanStack Router/Query, C#/.NET, ASP.NET Core, Identity, EF Core, PostgreSQL, säkerhet, React Native/Expo, testning (Vitest, xUnit), verktyg (git, pnpm, Turborepo, CI).
- **Avslöja inte svaren.** Vänta på användarens svar, rätta kort (rätt/delvis/fel + det viktigaste i 2–4 meningar). Säger hen "vet inte": ledtråd först.
- **Logga** varje block i `.claude/larande/logg.md` (privat, gitignore) i samma format som de som redan finns, och uppdatera status när användaren har svarat (`ny` → `rätt`/`delvis`/`fel` + datum). Frågor med `fel` tas upp igen i ett senare block eller i `/quiz`.
- **Nivå:** användaren kan bygga projekt och förstår helheten, men har skrivit lite kod själv på sistone. Svarar hen lätt rätt – gå djupare (avvägningar, alternativ). Svarar hen fel – enklare och mer konkret.
- Användaren styr: "hoppa över" hoppar över ett block, "pausa lärandet" stänger av blocken tills hen säger till, "mer om det här" ger en fördjupning. `/quiz` ger 5 repetitionsfrågor ur loggen (`.claude/skills/quiz`, privat).

## Git

- **Committa och pusha aldrig.** Användaren committar själv. En hook stoppar `git commit` och `git push`.
- Avsluta med ett commit-meddelande på svenska: kort rubrik, tom rad, punktlista. Sist: `Co-Authored-By`-raden från systemet.
- CI (`.github/workflows/ci.yml`) kör format:check, lint, typecheck, test och build vid push (allt) och PR mot `main` (påverkade paket), plus ett säkerhetsjobb (audit av npm och NuGet, gitleaks) och CodeQL för TypeScript och C#.

## Databas

- Modellen är `Data/AppUser.cs` + `Data/AppDbContext.cs` i `apps/api/Nathanget.Api`. Migreringarna i `Data/Migrations/` genereras – redigera dem bara om SQL:en måste justeras.
- Ny migrering: `dotnet ef migrations add <Namn> --project Nathanget.Api -o Data/Migrations`. Läs den innan du går vidare. Kör den: `dotnet ef database update --project Nathanget.Api`.
- Testerna kör migreringarna mot en tom PostgreSQL i Docker och misslyckas om modellen har ändrats utan migrering.
- Säg till innan en migrering raderar eller ändrar befintlig data. Föredra att lägga till kolumner (nullable eller med default) framför att döpa om eller droppa.
- `dotnet ef database drop` och `dotnet ef migrations remove` på en körd migrering kräver alltid uttryckligt godkännande från användaren i ett nytt meddelande.

## Kanban

GitHub Project 18 (`knixan`, "@Projekt-Näthänget"), vyn _Kanban_: https://github.com/users/knixan/projects/18/views/3. Repo `knixan/nathanget-monorepo`.

- Varje kort är en **issue** i repot som ligger i projektet. Titeln börjar med område i hakparentes: `[Auth]`, `[Profil]`, `[Säkerhet]`, `[Flaskpost]`, `[Gästbok]`, `[Vänner]`, `[Setup]` … Återanvänd ett befintligt område om det passar.
- **Börja en uppgift:** ber användaren dig jobba på ett kort – läs issuen (`gh issue view <nr>`) och flytta kortet till _In Progress_.
- **När du blir klar:** flytta kortet till _Done_ om allt i det är gjort, annars låt det stå kvar och skriv en kommentar på issuen om vad som återstår. Skapa nya kort för det som blir kvar eller som du upptäcker (t.ex. buggar, säkerhetsluckor).
- **Commit-meddelandet** nämner issuen: `Closes #<nr>` om kortet är klart, annars `Del av #<nr>`. När användaren pushar till `main` stänger GitHub issuen och projektet flyttar kortet till _Done_ (workflow "Item closed").
- Skriv issuens body i en fil och använd `--body-file` (långa heredocs i bash går sönder).
- Flytta inte kort, skapa inte kort och stäng inte issues utan att användaren har bett om kanban-uppdatering eller att det ingår i uppgiften. Säg vilka kort du har ändrat.
- `/kanban` (`.claude/skills/kanban`) visar tavlan och hjälper till att flytta och skapa kort.

| Vad         | ID                                                                                          |
| ----------- | ------------------------------------------------------------------------------------------- |
| Projekt     | `PVT_kwHODHG13M4Bhnqt`                                                                      |
| Status-fält | `PVTSSF_lAHODHG13M4Bhnqtzhgivlw` – Todo `f75ad846`, In Progress `47fc9ee4`, Done `98236657` |

```bash
# Lista korten (id = PVTI_… används för att byta status)
gh project item-list 18 --owner knixan --format json --limit 200

# Nytt kort
gh issue create -R knixan/nathanget-monorepo --title "[Område] Titel" --body-file kort.md
gh project item-add 18 --owner knixan --url <issue-url> --format json --jq .id
gh project item-edit --project-id PVT_kwHODHG13M4Bhnqt --id <item-id> \
  --field-id PVTSSF_lAHODHG13M4Bhnqtzhgivlw --single-select-option-id f75ad846
```

Att sätta status Done stänger issuen automatiskt (workflow "Auto-close issue"), och en stängd issue flyttas till Done ("Item closed"). Nya issues läggs **inte** till i projektet automatiskt – kör alltid `gh project item-add`.
