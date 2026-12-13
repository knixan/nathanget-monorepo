---
name: granska-kritiskt
description: 'Steg 6 i arbetsflödet: granska en ändring kritiskt på fem axlar: A trygghet för minderåriga (kontakt med vuxna, missbruk, rapportera/blockera, press), B säkerhet och personuppgifter (inloggning, ägarskap, vad svaret innehåller, GDPR), C API-kontraktet och klienterna (genererad kod, webb och mobil, gamla appversioner), D UI/UX och text (mobil, tema, tillgänglighet, svenska för en 13-åring), E befintlig data och databas (migreringar, samtidighet). Graderar fynd P0–P3 och prövar varje fynd innan rättning. Use after /granska-mot-planen, or when the user asks to review critically. Triggers on "granska kritiskt", "kritisk granskning", "red team", "är det här rätt", "är det här säkert", "/granska-kritiskt". Not a general bug hunt: that is /code-review.'
---

# Granska kritiskt

`/granska-mot-planen` frågar "gjorde vi det vi sa?". Det här steget frågar "är det vi sa
**rätt**, och är det tryggt för en 13-åring?". En plan kan vara uppfylld och funktionen ändå
öppna en väg till ett barn.

## 1. Vad granskas

Användaren committar själv. Diffen är därför:

- argumentet om det finns (`HEAD~3`, en commit, `#12`: commits med `#12` i meddelandet, `main`:
  allt sedan `git merge-base main HEAD`),
- annars det som inte är committat: `git status --short` och `git diff HEAD`. Nya filer syns
  inte i `git diff`, läs dem direkt.

Läs planfilen om det finns en. Kör bara de axlar diffen rör:

| Axel                                | Rörs när diffen har …                                                                                                        |
| ----------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- |
| **A. Trygghet för minderåriga**     | något en användare ser av, eller gör mot, en annan: profil, sök, vänner, gästbok, meddelanden, chatt; `Rules/Age.cs`, åldrar |
| **B. Säkerhet och personuppgifter** | `Features/`, `Http/`, `Program.cs`, `Data/AppUser.cs`, `lib/auth-client.ts` och `lib/api.ts` i apparna, mejl, inställningar  |
| **C. Kontraktet och klienterna**    | en endpoint, DTO eller gräns, `Http/OpenApiContract.cs`, `packages/api-client`                                               |
| **D. UI/UX och text**               | `.tsx`, `packages/design-tokens`, texter, mejl                                                                               |
| **E. Befintlig data och databas**   | `Data/`, migreringar, något som sparas eller läses från sparad data                                                          |

Axel A körs alltid när en användare kan se eller påverka en annan, även om planen inte
nämner ålder.

## 2. Axlarna, vad som granskas och mot vad

**A. Trygghet för minderåriga, mot `AGENTS.md` § Domänregler**

- Gå igenom ändringen fyra gånger: som 14-åring, som 17-åring, som vuxen och som vuxen som
  **ljugit om sin ålder**. Vad kan var och en hitta, se, skriva och skicka?
- Finns en omväg? En spärr på meddelanden hjälper inte om en vuxen når samma barn via gästboken,
  en vänförfrågan, en sökträff, en notis eller direkt via API:t.
- Gäller spärren på servern? Anropa endpointen direkt med `curl` i stället för att lita på att
  knappen är gömd.
- Vad händer på födelsedagen, när någon byter åldersband mitt i en konversation?
- Går det att blockera och rapportera det nya? Gäller blockeringen åt båda håll, och avslöjar
  svaret att man är blockerad?
- Fri text: kontaktuppgifter, länkar, konton på andra plattformar. Kan ort, skola och ålder
  tillsammans peka ut ett barn?
- Press: en siffra att jämföra sig med, "sett", "senast inloggad", ett krav på att svara.
- Finns ingen säker lösning ännu: säg att funktionen inte ska släppas, i stället för att mildra.

**B. Säkerhet och personuppgifter, mot `AGENTS.md` § Domänregler och skillen `dotnet`**

- Varje endpoint: inloggning eller medvetet öppen, rate limiting, användar-id ur inloggningen.
- **Ägarskap för varje id från klienten.** Byt ut id:t mot någon annans: vad händer? Svaret ska
  vara detsamma som för något som inte finns.
- Läs det **riktiga JSON-svaret**, inte DTO:n: vilka fält får en främling? Nytt svar till andra
  användare ska ha ett test som räknar upp exakt vilka fält som finns.
- Avslöjar statuskod, text eller **svarstid** om en adress har konto?
- Både cookie och token: gäller samma regler på båda vägarna? En `GET` ändrar aldrig något
  (skyddet mot CSRF bygger på det).
- Byte av lösenord, spärrat eller raderat konto: hur länge fungerar en gammal cookie eller token?
- Ny persondata: behövs den, vem ser den, försvinner den när kontot raderas, och står den i
  integritetspolicyn (`routes/integritetspolicy.tsx`)? Aldrig i loggar.
- Användartext i mejl eller HTML: är den escapad? Ingen `dangerouslySetInnerHTML`.
- Osäker på ett API (Identity, EF Core, MailKit)? Slå upp i dokumentationen.

**C. Kontraktet och klienterna, mot `AGENTS.md` § Gör så här**

- Ger `pnpm generate:api` en tom diff? Har en ny gräns kommit med till klienterna, eller står den
  skriven för hand någonstans?
- Skicka det klienten aldrig skickar: ett saknat fält, `null`, fel typ, ett tal som text, en för
  lång lista. Alltid 400 med begriplig text, aldrig 500.
- Samma feltext i `Rules/` och `messages.ts`?
- Mobilappar uppdateras inte samtidigt som servern. Slutar en äldre app fungera om ett fält tas
  bort, döps om eller blir obligatoriskt?
- Webbens cache: syns ändringen utan omladdning, och är den borta efter utloggning?

**D. UI/UX och text**

- Skärmbilderna från `/granska-i-appen` är underlaget: titta på dem igen med de här frågorna.
- Förstår en 13-åring vad som händer, och **vem som kommer att se** det hen skriver?
- Farliga val är tydliga, trygga val är förvalda.
- Mobil först: tryckytor, 320 px utan sidscroll, tangentbordet döljer inte spara-knappen.
- Färger från temats tokens, läsbara i ljust och mörkt läge. Fokus syns, ikoner har etikett.
- Texter: svenska, korta, säger vad användaren gör nu. Felet säger hur man rättar det.

**E. Befintlig data och databas, mot `AGENTS.md` § Databas**

- Konton som skapades **före** ändringen: fungerar de? Vad får de i den nya kolumnen?
- Läs migreringens SQL (`dotnet ef migrations script --project Nathanget.Api`): raderar, döper
  om eller låser den något? Säg till användaren om data försvinner.
- Två anrop samtidigt: dubbelklick, två flikar. Hindrar databasen dubbletten (unikt index), eller
  bara koden?
- Listor: finns en gräns för antalet rader, och ett index för sökningen?
- Raderas en användare: vad händer med raderna som pekar på hen?

## 3. Underagenter, bara när diffen är stor

Är diffen stor (många filer, flera axlar) kan en underagent (`general-purpose`) ta en axel. Högst
tre samtidigt, och säg det till användaren innan. Ge den bara: diffkommandot, planfilens sökväg,
axelns frågor ovan och raden "Granska bara, ändra inga filer, starta inga skills eller agenter."
Aldrig din egen sammanfattning av arbetet: poängen är en läsare som inte skrev koden.

## 4. Gradera, och pröva varje fynd

- **P0** en vuxen kan se för mycket av eller kontakta ett barn, åldersgränsen går att komma runt
  via API:t, läckt eller förlorad data, någon kan läsa eller ändra en annans uppgifter, en hemlig
  nyckel ute
- **P1** en spärr som bara finns i klienten, ett svar som avslöjar vem som har konto, något som
  inte går att göra, en sparning som tappas, 500 på vanlig inmatning, GDPR saknas för ny data
- **P2** synligt fel som användaren märker (text, layout på telefon, kontrast)
- **P3** kantfall, kosmetik, förbättring

Ett fynd är **bekräftat** först när du reproducerat det (ett test, ett `curl`-anrop, en
skärmbild) och hittat varför. Prova bara mot den lokala, tillfälliga databasen. Avvisar du ett
fynd: säg mekanismen som gör att det fungerar, inte bara att det fungerade där du tittade.

Kolla `gh issue list -R knixan/nathanget-monorepo` innan du rapporterar något som saknas: står
det redan på ett kort är det inget nytt fynd, om diffen inte gör det värre eller **behöver**
kortet först. Behövs ett beslut som bara användaren kan ta: lägg det under "Frågor".

## Ut

```
## Granska kritiskt, <axlarna som kördes>
P0/P1/P2/P3 per fynd: vad · vem drabbas · var (fil:rad eller skärmbild) · regel (AGENTS.md §) · bekräftat ja/nej
Avvisade: <fynd>, <varför det inte håller>
Frågor: <beslut som behövs från användaren>
Inte granskat: <axel>, <varför>
```

Rätta bekräftade P0 till P2. P0 och P1 får ett test som faller före rättningen, P2 bara om samma
fel kommit tillbaka. Sedan steg 6 i `/arbetsflode`.

Ett fel som är värt ett test blir ett test, inte en rad här. Den här skillen ska vara lika kort
om ett år.
