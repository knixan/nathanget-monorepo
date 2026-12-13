---
name: grill-me
description: 'Grilla användaren om en plan, ett beslut, en idé eller ett kanban-kort tills ni förstår den på samma sätt. Use when the user says "grill" in any form ("grill me", "grilla mig", "/grill-me"), or brings a vague idea or feature without clear scope, behaviour, edge cases or a way to tell when it is done. Also step 2 in /arbetsflode. Not for a task that is already clearly specified.'
---

# Grill me

Fortsätt ställa frågor tills ni båda förstår planen på samma sätt. Skriv på svenska.

## Varje runda

1. Lista de öppna frågor du kan ställa nu, alltså de som inte hänger på ett svar du fortfarande
   väntar på. Ställ **högst 4 per runda**, först de vars svar öppnar eller stänger flest andra
   frågor.
2. Varje fråga förklarar saken först: vad det är (en mening), hur det fungerar i Näthänget
   idag, ett konkret exempel (en 14-åring som skriver i en gästbok, en 19-åring som söker
   användare) och alternativen. Använd aldrig ett filnamn eller en komponent som om användaren
   kände till den. Numrera och ge ditt förslag, formulerat så att "ja" godtar det:

   ❓ F1, <rubrik>: <frågan>

   ➡️ <föreslaget svar>

3. Vänta på svaren. Räkna ut vilka nya frågor svaren öppnat, och ställ nästa runda.

Slå upp fakta själv i koden, i `AGENTS.md`, i kanban-kortet
(`gh issue view <nr> -R knixan/nathanget-monorepo`) eller i dokumentationen. Fråga bara
användaren om **beslut**.

Säkerhetsreglerna i `AGENTS.md` § Domänregler är redan beslutade. Fråga inte om de ska gälla,
utan hur funktionen ska fungera inom dem. Krockar idén med en regel: säg det rakt ut.

## Frågor som ofta glöms här

Ta med de som berör planen, hoppa över resten:

- **Ålder:** vad ser en 13-åring, en 17-åring och en vuxen? Vad händer den dag någon fyller 16
  eller 18, med vänner, meddelanden och inlägg som redan finns?
- **Kontakt:** kan någon nå en person som inte sagt ja till det? Går det att blockera, och vad
  ser den blockerade?
- **Missbruk:** hur skulle en vuxen med fel avsikt, en mobbare eller en spammare använda det?
  Går det att rapportera, och vem tar hand om rapporten?
- **Synlighet:** vem ser det, inloggad och utloggad? Säger det något om var ett barn bor,
  går i skola eller brukar vara?
- **Press:** skapar det en siffra att jämföra sig med (antal, sett, senast inloggad)?
- **Text från användare:** hur lång får den vara? Vad händer med länkar, telefonnummer och
  konton på andra plattformar?
- **Ångra och radera:** kan man ändra sig? Vad händer med det man skrivit när kontot raderas?
- **Data och GDPR:** behövs uppgiften verkligen? Hur länge sparas den?
- **Webb och mobil:** båda nu, eller en först? Hur ser det ut på en smal telefon?
- **Tomt läge:** ny användare utan vänner, tom gästbok, inga träffar.
- **Befintlig data:** vad händer med konton som redan finns? Behövs en migrering?

## Klart

Klart när inga öppna frågor finns kvar och inget antas utan att det sägs. Skriv då ner vad ni
kommit överens om under tre rubriker: **Det här gör vi** · **Det här gör vi inte** · **Det här
antar vi**. Högst 15 rader. Finns en planfil: uppdatera den och läs den från början till slut,
en plan som ändrats i omgångar säger lätt emot sig själv. Gör ingenting av planen förrän
användaren bekräftat att ni är överens.
