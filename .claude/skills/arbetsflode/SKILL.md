---
name: arbetsflode
description: 'Arbetsflödet för ett kanban-kort i Näthänget, i sex steg med en grind per steg: plan → samsyn (/grill-me) → bygg och kontroller → prova i appen (/granska-i-appen) → granska mot planen (/granska-mot-planen, startas av användaren) → kritisk granskning (/granska-kritiskt) och fler rundor tills användaren är nöjd. Use at the start of every task that changes the API, the web or the mobile app. Triggers on "börja på #12", "bygg #12", "jobba på kortet", "nytt kort", "ny uppgift", "arbetsflödet", "/arbetsflode".'
---

# Arbetsflödet, sex steg med en grind per steg

Gäller varje kort som ändrar API:t, webben eller mobilen. Kör stegen i ordning och gå inte
vidare förrän stegets **grind** håller. Säg i chatten vilket steg du är på ("Steg 3 av 6: …").

## Hur stort är kortet?

| Storlek      | Exempel                                                  | Steg                                     |
| ------------ | -------------------------------------------------------- | ---------------------------------------- |
| **Städning** | stavfel, kommentar, beroende, konfig, CI, inget som syns | bara kontrollerna i steg 3               |
| **Litet**    | en text, en färg, en rättning i en fil, ingen ny logik   | 1 (kort plan, utan grill-me) → 3 → 4 → 6 |
| **Vanligt**  | allt annat                                               | alla sex                                 |

Syns ändringen för en användare (en sida, en text, ett mejl) är steg 4 alltid med.
Kortet är aldrig **Litet** om det rör ålder, inloggning, behörighet, vad andra användare får
se, kontakt mellan användare, API-kontraktet eller databasen. Osäker? Välj den större. Säg
vilken storlek du valt och varför.

Säger användaren "bara gör det" eller att ett steg ska hoppas över: gör det, men skriv i
sammanfattningen vilka steg som inte är gjorda.

## Steg 1, plan

1. **Läs kortet:** `gh issue view <nr> -R knixan/nathanget-monorepo --comments`, och flytta
   det till _In Progress_ (`AGENTS.md` § Kanban). Korttexten är ett minne, inte ett facit:
   äldre kort beskriver den borttagna Hono-backenden (Prisma, `shared-types`). Kontrollera påståenden mot koden.
2. **Är det redan gjort?** `git log --oneline --grep "#<nr>"` och sök i koden.
3. **Läs först:** `AGENTS.md`, skillen `dotnet` om `apps/api` berörs,
   `apps/mobile/AGENTS.md` om mobilen berörs, och dokumentationen för det du ska använda.
   Gissa aldrig ett API för auth, databas eller säkerhet.
4. **Planera i plan mode**, gärna med högre effort än bygget. Planen är det billigaste
   stället att hitta ett fel på.
5. **Planen innehåller:**
   - **Kortversionen överst** (högst 12 rader): en mening om vad användaren märker, en rad
     per steg med filnamn, sedan _Senare_ / _Inte_.
   - **Läge-raden** (se nedan).
   - **Delarna:** en rad var för API, webb och mobil: vad ändras, eller "oförändrad". Ändras
     kontraktet: vilken endpoint, DTO eller gräns?
   - **Minderåriga:** vem kan se eller göra vad, uppdelat på en 13-åring, en 17-åring, en
     vuxen och en utloggad. Kan det bli en väg för en vuxen att hitta eller kontakta ett barn?
   - **Säkerhet och GDPR:** inloggning, ägarskap, rate limiting, fält i svaret. Ny
     persondata: behövs den, vem ser den, och hur raderas den?
   - **Befintlig data:** vad händer med konton och profiler som redan finns? Behövs en
     migrering, och raderar eller ändrar den något?
   - **Risker:** vad som kan gå sönder, vad du kontrollerat i koden, hur planen undviker det.
   - **Verifiering:** vilket test, vilken sida och vad man ska se när det är rätt.
6. **Riskgranska planen själv** innan du visar den: "vad går sönder om jag gör detta, och vem
   skulle kunna missbruka det?"

**Läge-raden.** Överst i planfilen, under kortversionen, står en rad du uppdaterar vid varje
grind. En lång session sammanfattas och glömmer annars var den var:

```
Läge: steg 4 av 6 klart (provat i appen 2026-12-14). Nästa: /granska-mot-planen.
```

**Grind:** planfilen finns med kortversion och Läge-rad överst, och kortversionen står också
i chatten.

## Steg 2, samsyn

Kör `/grill-me` på planen. Uppdatera planfilen efter varje svar och läs den hela innan du ber
om ja.

**Grind:** inga öppna frågor, och användaren har godkänt planen (ExitPlanMode).

## Steg 3, bygg och kontrollera

Bygg enligt planen och `AGENTS.md`. Visar det sig svårare än planen: tillbaka till steg 1 i
stället för att improvisera.

```bash
pnpm generate:api   # bara om en endpoint, DTO eller gräns ändrats
pnpm format:check && pnpm typecheck && pnpm lint && pnpm test   # Docker måste vara igång
pnpm build          # vid ändringar i konfig, beroenden eller api-client
```

Har modellen ändrats: skapa migreringen enligt `AGENTS.md` § Databas och läs den. Kör den inte
mot användarens databas utan att fråga.

**Grind:** alla kontroller är gröna, och nya regler har tester enligt "Klart betyder".

## Steg 4, prova i appen. Hoppa aldrig över det när något syns

Gröna tester betyder inte att det blev rätt. Kör `/granska-i-appen`: öppna webben, klicka som
en användare, ta skärmbilder och visa dem. Avsluta med **Prova själv** och vänta på svar.

Går appen inte att starta, eller går sidan inte att nå: säg det rakt ut. Då är steget **inte
klart**. Skriv aldrig "klart" eller "fungerar" utifrån tester och kodläsning.

**Grind:** skärmbilder av varje berört läge är öppnade och visade, inga nya fel i konsolen,
och **användaren har själv öppnat appen och sagt att det ser rätt ut**.

## Steg 5, granska mot planen

Bara användaren kan starta den, för att den är tung (två granskare i underagenter).
**Stanna** och skriv:

```
Steg 5 av 6: skriv /granska-mot-planen när du vill köra granskningen (tung, några minuter).
```

Starta den aldrig själv, och gå inte vidare utan den, utom när användaren säger att steget ska
hoppas över.

**Grind:** inga "saknas" eller "fel gjort" kvar på Planen-axeln. Det som medvetet inte gjorts
står i sammanfattningen.

## Steg 6, kritisk granskning och fler rundor

1. Kör `/granska-kritiskt`.
2. **Pröva varje fynd innan du rättar:** reproducera, hitta orsaken, rätta. P0 och P1 får ett
   test som faller före rättningen. Ett fynd som inte håller redovisas med skälet.
3. **Leta samma orsak på syskonställena:** webb och mobil, cookie och token, egen och andras
   profil, registrera och redigera, andra endpoints i samma område.
4. **Byt vinkel varje runda.** Från andra rundan: `/code-review medium`.
5. **Stoppregel:** en runda med 0 bekräftade P0 till P2 är klar. Högst 3 rundor; hittar runda 3
   fortfarande P0 till P2, stanna och rapportera.
6. Kör om steg 4 efter varje rättning som syns, med en ny _Prova själv_.

**Grind:** användaren säger att hen är nöjd, och kontrollerna i steg 3 är gröna.

## Sist

Följ "Klart betyder" i `AGENTS.md`: kanban, commit-meddelande och "Lär dig"-block. Committa
och pusha aldrig själv.

## Lärdomar, oftast ingen text alls

Ett fel som är värt ett test blir ett **test** bredvid koden, inte en rad i en regelfil. Ställ
tre frågor i ordning:

1. **Händer det igen på ett annat kort?** Nej → lärdomen stannar i commit-meddelandet.
2. **Kan en dator kontrollera det?** Ja → ett test. Gäller det alla endpoints passar
   `EndpointSecurityTests`.
3. **Annars** → föreslå en rad till `AGENTS.md` och skriv in den bara om användaren säger ja.
   Korta hellre en gammal rad än lägg till en ny.

Den här skillen ändras inte av ett enskilt kort.
