# Näthänget

Monorepo för **Näthänget** – webb, mobil och backend i ett och samma repo,
hanterat med [Turborepo](https://turbo.build/) och [pnpm workspaces](https://pnpm.io/workspaces).

## Teknikstack

| Del                               | Teknik                                                                                         |
| --------------------------------- | ---------------------------------------------------------------------------------------------- |
| **Web** (`apps/web`)              | Vite 8, React 19, TanStack Router + Query, Tailwind v4, shadcn/Radix UI, react-hook-form + zod |
| **Mobile** (`apps/mobile`)        | Expo (React Native 0.86), expo-router, TanStack Query, react-hook-form + zod                   |
| **Backend** (`apps/api`)          | ASP.NET Core 10, Identity, EF Core (PostgreSQL/Neon), MailKit (Gmail SMTP)                     |
| **Delat** (`packages/api-client`) | Typer, zod-scheman och gränser genererade från C# (OpenAPI → Orval)                            |
| **Verktyg**                       | pnpm 9, Turborepo, TypeScript, oxlint                                                          |

## Struktur

```
apps/
  api/            ASP.NET Core-API + Identity + EF Core
  backend/        Gamla Hono-API:t – används inte längre, tas bort i #55
  web/            Vite + React SPA
  mobile/         Expo-app
packages/
  api-client/     Typer och zod-scheman, genererade från C#
  shared-types/   Används bara av gamla Hono-API:t, tas bort i #55
  design-tokens/  Färger, rundningar och typsnitt för webb och mobil
```

Auth-flödet: både web och mobil pratar med backendens `/auth/*`. Webben loggar in med en
HttpOnly-cookie, mobilen med ett kort access-token och ett refresh-token i SecureStore.
Web proxar `/api/*` → `http://localhost:3002` via Vite (se `apps/web/vite.config.ts`).
Mobil pekar på `EXPO_PUBLIC_API_URL` (default `http://localhost:3002`).

## Förkrav

- **Node** >= 22
- **pnpm** 9.15.0 (`corepack enable` rekommenderas)
- En **PostgreSQL**-databas (t.ex. [Neon](https://neon.tech/))
- Ett **Gmail-konto med app-lösenord** för riktiga verifieringsmejl (frivilligt lokalt)
- **.NET 10 SDK** (senaste 10.0.x) och `dotnet tool install --global dotnet-ef`
- **Docker** för databastesterna i `apps/api`

## Kom igång

```bash
# 1. Installera alla workspace-beroenden
pnpm install

# 2. Ange en egen utvecklingsdatabas (inte den Hono använde). Hemligheten sparas utanför
#    repot med dotnet user-secrets, aldrig i appsettings.json.
cd apps/api
dotnet user-secrets set "ConnectionStrings:Default" "Host=...;Database=...;Username=...;Password=...;SSL Mode=Require" --project Nathanget.Api

# 3. Skapa tabellerna
dotnet ef database update --project Nathanget.Api

# 4. Starta allt i dev-läge (från repo-roten)
cd ../..
pnpm dev
```

Utan mejlinställningar skrivs verifieringsmejlen ut i API:ts terminal – kopiera länken
därifrån. Så skickar du riktiga mejl:

```bash
cd apps/api
dotnet user-secrets set "Email:User" "adress@gmail.com" --project Nathanget.Api
dotnet user-secrets set "Email:Password" "app-lösenordet" --project Nathanget.Api
```

> Så länge `apps/backend` finns kvar startar `pnpm dev` även den, och då behövs dess `.env`.
> Starta annars bara det du behöver: `pnpm --filter @nathanget/api --filter @nathanget/web dev`.

Standardportar i dev:

| Tjänst        | URL                   |
| ------------- | --------------------- |
| API (.NET)    | http://localhost:3002 |
| Web           | http://localhost:5173 |
| Mobile (Expo) | http://localhost:8081 |

### Köra en enskild app

```bash
pnpm --filter @nathanget/web dev
pnpm --filter @nathanget/api dev
pnpm --filter @nathanget/mobile start      # Expo; tryck a / i / w för android / ios / web
```

## Inställningar

### `apps/api`

Lokalt: `dotnet user-secrets`. Produktion: miljövariabler med `__` i stället för `:`
(t.ex. `ConnectionStrings__Default`). Saknas något obligatoriskt startar API:t inte.

| Inställning                 | Beskrivning                                                                             |
| --------------------------- | --------------------------------------------------------------------------------------- |
| `ConnectionStrings:Default` | PostgreSQL i Npgsql-format. Obligatorisk.                                               |
| `Auth:WebUrl`               | Webbens adress i verifieringslänken. Obligatorisk i produktion, lokalt `localhost:5173` |
| `Email:User`                | Gmail-adress som skickar mejlen. Obligatorisk i produktion                              |
| `Email:Password`            | Gmail app-lösenord (inte kontolösenordet). Obligatorisk i produktion                    |
| `Email:Host`, `Email:Port`  | SMTP-server, default `smtp.gmail.com` och `587` (STARTTLS)                              |
| `Cors:Origins`              | Tillåtna origins, default webben (5173) och Expo (8081)                                 |

I Development finns API-dokumentationen på http://localhost:3002/scalar och
OpenAPI-dokumentet på http://localhost:3002/openapi/v1.json.

### `apps/mobile`

| Variabel              | Beskrivning                                                                                |
| --------------------- | ------------------------------------------------------------------------------------------ |
| `EXPO_PUBLIC_API_URL` | URL till backend (default `http://localhost:3002`). På en telefon: datorns IP. Blir publik |

## API-kontraktet: C# → web och mobil

Gränser och regler skrivs en gång, i `apps/api/Nathanget.Api/Rules/`. Klienterna får dem
genererade:

```
C#-typer och Rules/  →  packages/api-client/openapi.json  →  src/generated (zod, via Orval)
```

```bash
pnpm generate:api    # efter varje ändring av endpoints, DTO:er eller gränser
```

Checka in resultatet. Testerna i `apps/api` och `packages/api-client` misslyckas om den
genererade koden är inaktuell.

## Design: färger, rundningar och typsnitt

Webben och mobilen delar designvärden via `packages/design-tokens`. Ändra i `src/index.ts`
och generera om webbens CSS-fil (`theme.css`):

```bash
pnpm --filter @nathanget/design-tokens generate
```

Mobilen importerar värdena direkt. Byter du typsnitt ska typsnittsfilerna också bytas i
`apps/web/index.html`, `apps/mobile/src/constants/theme.ts` och `apps/mobile/src/app/_layout.tsx`.

## Scripts (repo-roten)

Alla kör via Turborepo över hela workspacet:

| Kommando         | Gör                           |
| ---------------- | ----------------------------- |
| `pnpm dev`       | Startar alla appar i dev-läge |
| `pnpm build`     | Bygger alla paket             |
| `pnpm lint`      | Lintar alla paket             |
| `pnpm typecheck` | Typkollar alla paket          |
| `pnpm test`      | Kör tester (vitest, xUnit)    |

## Tester

- **`apps/api`** (xUnit v3): enhetstester för reglerna i `Rules/`, integrationstester för
  registrering, inloggning och profiler mot en riktig PostgreSQL som startas i Docker.
  Utan Docker misslyckas bara de testerna.
- **`packages/api-client`** (Vitest): formulärscheman, feltexter, tokenhantering och att den
  genererade koden är aktuell.
- **`packages/design-tokens`**: att `theme.css` stämmer med värdena i `src/index.ts`.

```bash
pnpm test                                # alla
pnpm --filter @nathanget/api test        # bara C#
```

## AI-agenter

Regler för AI-agenter (Claude Code m.fl.) står i [`AGENTS.md`](AGENTS.md): struktur,
säkerhetsregler för minderåriga, dokumentationslänkar (`llms.txt` per bibliotek och
version), vad "klart" betyder, git, databas och kanban. `CLAUDE.md` pekar på samma fil.

- `.claude/hooks/` – stoppar `git commit`/`git push` från agenter (användaren committar
  själv) och formaterar med Prettier + lintar (oxlint i web, eslint i mobile, `dotnet format` i api) varje fil
  agenten ändrar.
- `/arbetsflode` – sex steg från kort till klart: plan, samsyn (`/grill-me`), bygg, prova i
  webbläsaren (`/granska-i-appen`), granska mot planen (`/granska-mot-planen`, startas bara av
  användaren) och kritisk granskning (`/granska-kritiskt`).
- `/kanban` – visar tavlan, föreslår nästa kort och flyttar/skapar kort.
- Lärande: efter större uppgifter avslutar agenten med ett kort "Lär dig"-block med frågor.
  Loggen (`.claude/larande/`) och `/quiz` är privata och ligger i `.gitignore`.

### Kanban

Tavlan är [GitHub Project 18](https://github.com/users/knixan/projects/18/views/3). Varje
kort är en issue i det här repot med område i titeln, t.ex. `[Säkerhet] Rapporteringsfunktion`.

| Händelse                                  | Vad som händer på tavlan                     |
| ----------------------------------------- | -------------------------------------------- |
| En issue skapas i repot                   | Läggs till i _Todo_ (workflow "Auto-add")    |
| Agenten börjar på ett kort                | Flyttas till _In Progress_                   |
| En commit med `Closes #23` pushas på main | Issuen stängs och kortet flyttas till _Done_ |
| Ett kort sätts till _Done_                | Issuen stängs (workflow "Auto-close issue")  |

Skriv `Del av #23` i commit-meddelandet om kortet inte är helt klart.

## Databas (EF Core)

Modellen ligger i `apps/api/Nathanget.Api/Data/` (`AppUser.cs`, `AppDbContext.cs`) och
bygger på ASP.NET Core Identitys tabeller med extra fält på användaren.

```bash
cd apps/api
dotnet ef migrations add <Namn> --project Nathanget.Api -o Data/Migrations   # ny migrering
dotnet ef database update --project Nathanget.Api                            # kör den
```

Inloggning sker med **e-post eller smeknamn** och kräver bekräftad e-post. Förnamn är
frivilligt, efternamn samlas inte in.

## CI

`.github/workflows/ci.yml` körs vid push och PR mot `main`. Den installerar beroenden,
kollar formatering (`prettier --check`), genererar Prisma-klienten (tas bort i #55) och kör `lint`,
`typecheck`, `test` och `build` – men bara på de paket som påverkats av ändringen
(`turbo run ... --filter="...[ref]"`).

Ett separat `security`-jobb kör `prisma validate`, `pnpm audit --prod` (high+), kontroll av
NuGet-paketen och gitleaks (hemlighetsskanning). `.github/workflows/codeql.yml` kör CodeQL
för TypeScript och C# vid push, PR och varje måndag, och `.github/dependabot.yml` föreslår veckovisa uppdateringar av
npm- och NuGet-beroenden och GitHub Actions. Pågående CI-körningar för samma ref avbryts när en
ny push kommer.

Rekommenderat i GitHub: skydda `main` (Settings → Branches) med obligatoriska checks
och kräv PR – jobben `ci` och `security` samt CodeQL.

### Köra CI lokalt

Kör samma steg som CI innan du pushar:

```bash
pnpm install --frozen-lockfile
pnpm format:check
pnpm --filter @nathanget/backend prisma:generate
pnpm turbo run lint typecheck test build --filter="...[HEAD^1]"
```

`--filter="...[HEAD^1]"` = bara paket som ändrats sedan förra commiten (plus det som beror på dem),
precis som CI. **Kör från repo-roten**, inte inifrån en app-mapp.

Vill du testa **hela** monorepot oavsett vad som ändrats:

```bash
pnpm format && pnpm turbo run lint typecheck test build
```

## Backend-säkerhet

- **Validering på servern** av ålder, villkor och alla fält (`Rules/`). Födelsedatum, kön vid
  födseln och e-post lämnas aldrig ut till andra användare.
- **Lösenord** hashas med PBKDF2 (210 000 varv). Tio felaktiga försök låser kontot i fem minuter.
- **Konton avslöjas inte:** registrering, ny länk och inloggning svarar likadant oavsett om
  e-postadressen har ett konto.
- **Cookien** är HttpOnly, Secure och SameSite=Strict (skydd mot XSS-stöld och CSRF).
- **Rate limiting** per IP: 20 anrop/min på inloggning, registrering och mejl, 120 på övrigt.
  Den ligger i minnet och räcker för en serverinstans.
- Säkerhetsheaders, max 100 KB request-body och en felhanterare som inte läcker interna fel.

**Innan produktion** (se kanban): bakom en proxy måste `ForwardedHeaders` konfigureras, annars
delar alla användare samma IP i rate limiting. Data Protection-nycklarna måste sparas utanför
containern, annars loggas alla ut vid varje omstart.
