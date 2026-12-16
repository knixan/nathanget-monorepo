---
name: granska-i-appen
description: 'Steg 4 i arbetsflödet: prova en ändring i den riktiga appen. Starta API:t mot en tillfällig databas i Docker och webben på 5173, skapa egna testkonton, klicka flödet som en 14-åring, en vuxen och en utloggad, ta och ÖPPNA skärmbilder av varje läge (ljust/mörkt, telefon/dator, 320 px), läs konsolen, och kontrollera vad API-svaret faktiskt innehåller. Use after building and before /granska-mot-planen, and again after fixes that show in the UI. Triggers on "prova i appen", "testa hur det blev", "ta skärmbilder", "visuell QA", "granska i UI", "/granska-i-appen".'
---

# Granska i appen

Testerna räknar ingen layout och klickar inte som en användare. Ett grönt test på vad API:t
**svarar** säger inget om vad som **syns**, eller om sidan går att använda på en telefon. Det
här steget fångar det.

## 1. Starta mot en tillfällig databas

Använd aldrig användarens egen utvecklingsdatabas: den ligger i `user-secrets` och används om
du inte anger något annat. Kolla först att portarna 3001 och 5173 är lediga. Går redan en
server där är den troligen användarens: rör den inte, fråga.

```bash
docker run -d --rm --name nathanget-granska -e POSTGRES_PASSWORD=test \
  -p 127.0.0.1:5544:5432 postgres:17-alpine

# Från apps/api
export CS="Host=127.0.0.1;Port=5544;Database=postgres;Username=postgres;Password=test"
dotnet ef database update --project Nathanget.Api --connection "$CS"

# I bakgrunden (run_in_background), logga till scratchpad-mappen
ConnectionStrings__Default="$CS" Email__User="" \
  dotnet run --project Nathanget.Api --launch-profile http > <scratchpad>/api.log 2>&1

# I bakgrunden, från repo-roten
pnpm --filter @nathanget/web dev
```

`Email__User=""` gör att inga riktiga mejl skickas: de skrivs i `api.log`. Vänta tills
`http://localhost:3001/health` svarar.

Svarar Docker inte: säg det, be användaren starta Docker Desktop, och gå inte över till den
riktiga databasen.

## 2. Testkonton

Skapa dem själv via `/register`: databasen är tillfällig. Använd adresser på `@example.com`.
Verifieringslänken finns i `api.log` (sök efter `verify-email`).

Ta de åldrar ändringen rör, räknat från dagens datum:

| Konto        | Varför                                                            |
| ------------ | ----------------------------------------------------------------- |
| 12 år        | ska nekas vid registrering                                        |
| 14 och 17 år | de två åldersbanden, 13–15 och 16–18                              |
| 20 år        | vuxen: ska inte kunna se eller nå mer av ett barn än planen säger |

- Inloggning, registrering och mejl tål 20 anrop per minut. Får du 429 är det spärren som
  fungerar: vänta en minut, ändra den inte.
- Två inloggade samtidigt: en egen webbläsarkontext per konto, annars delar de cookie.

## 3. Verktyg och skärmbilder

- Använd skillen `browser-automation` (huvudlös webbläsare: konsol, nätverk, DOM, skärmbild).
- Lägg skript, loggar och skärmbilder i scratchpad-mappen, aldrig i repot.
- **Gissa inte en etikett, slå upp den** i `apps/web/src/routes/` eller `components/`.
- Klicka på knappar via namn (`getByRole("button", { name: /bekräfta/i })`), aldrig "första
  knappen": det är menyn i sidhuvudet.
- Anropa API:t inifrån sidan (`page.evaluate(() => fetch("/api/…"))`), så att cookien skickas
  precis som för en användare.
- De runda ikonerna längst ner är TanStacks utvecklarverktyg. De täcker menyraden i dev, men
  finns inte i produktion: det är inget fynd.
- Mörkt läge följer datorns inställning (`prefers-color-scheme`), det finns ingen knapp.
  I Playwright: `page.emulateMedia({ colorScheme: "dark" })`, och kontrollera att `<html>` har
  klassen `dark`.

## 4. Vad du provar, som användaren, inte som koden

Gå flödet från början med riktiga klick:

- **Varje läge:** tomt (nytt konto), fyllt, laddning, fel. Ljust och mörkt. Telefon (390 px) och
  dator. Smalaste skärmen (320 px): mät
  `document.documentElement.scrollWidth > document.documentElement.clientWidth`.
- **Det sparade mot det synliga:** spara, ladda om sidan, öppna igen. Står samma sak kvar?
- **Andras ögon:** öppna samma sak som ett annat konto. Titta på sidan **och** på JSON-svaret i
  nätverkspanelen: ett fält som inte visas men skickas är ändå läckt. Inga e-postadresser,
  inget födelsedatum, ingen enskild användares närvaro (online, senast online).
- **Behörighet:** öppna sidan utloggad, via direktlänk. Den ska skicka till `/login`, och efter
  inloggning tillbaka. Logga ut, tryck bakåt: ska inget privat synas.
- **Byt konto:** logga ut, logga in som någon annan i samma flik. Syns något från förra kontot?
- **Elak inmatning:** en lång text, bara blanksteg, emojis, `<b>hej</b>`, en länk, åäö.
- **Ångra:** går det att tömma ett fält, ta bort ett val, avbryta? Prova båda håll.
- **Texter:** svenska, begripliga för en 13-åring, inga tekniska fel.
- **Konsolen:** läs `console` och `pageerror` under hela körningen. Nya varningar räknas.
- **Tillgänglighet** vid nytt UI: kontrast i båda lägena, etiketter på knappar med bara ikon,
  synligt fokus med tangentbordet.

## 5. Mobilen

Agenten kan inte se mobilappen på en telefon. Gör det som går
(`pnpm --filter @nathanget/mobile exec expo export --platform android --output-dir <scratchpad>/export`
visar att den bygger) och skriv att skärmen **inte är provad**. Användaren provar själv i Expo Go eller
en dev build, med datorns IP i `EXPO_PUBLIC_API_URL`.

## 6. Öppna bilderna

Ta en skärmbild efter varje steg och **öppna den**. En bild som aldrig öppnats är ingen
granskning. Leta efter tomma rutor, text som klipps eller sticker ut, låg kontrast och fel färg
i mörkt läge.

## 7. Städa

Stoppa de servrar **du** startat och `docker stop nathanget-granska` (databasen försvinner).
Kontrollera att 3001 och
5173 är lediga efteråt: på Windows kan Vite leva kvar när kommandot stoppats. Behöver användaren prova samma sak: låt allt gå tills hen svarat, och säg att det är igång.

## Ut

- Skärmbilderna visade i chatten (Markdown-bild med full sökväg).
- En kort lista: **vad jag såg** · **vad som var fel** · **vad jag inte kunde prova** (och
  varför, t.ex. telefonen eller ett riktigt mejl).
- **Prova själv**, högst sex rader, så att användaren ser det med egna ögon:

  ```
  Prova själv
  • Öppna http://localhost:5173/profil/redigera i smalt fönster
  • Skriv i fältet Om mig och välj en avatar
  • Rätt: <exakt vad som ska synas>
  • Spara och ladda om sidan, det ska stå kvar
  ```

- Fel du hittar rättas och provas om innan nästa steg. Steget är klart först när användaren
  sagt att det ser rätt ut.
