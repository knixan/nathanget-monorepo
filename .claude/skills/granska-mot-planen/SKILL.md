---
name: granska-mot-planen
description: "Granska ändringen på två separata axlar, var och en i en egen underagent: Planen (gör diffen det planen och kanban-kortet bad om, i API, webb och mobil, utan att något saknas eller gjorts fel?) och Reglerna (bryter den mot en skriven regel i AGENTS.md som ingen lint eller test redan fångar?). Startas bara av användaren med /granska-mot-planen. Not a bug hunt: that is /code-review."
argument-hint: "[planfil | #kortnummer | ingen] [HEAD~N | main]"
disable-model-invocation: true
---

# Granska mot planen

Två frågor, hålls isär med avsikt:

- **Planen**: är det rätt sak? Gör diffen det planen och kortet bad om?
- **Reglerna**: är det byggt så som `AGENTS.md` säger att saker byggs här?

En ändring kan klara den ena och falla på den andra. Varje axel körs i en egen underagent så
att ingen färgar den andra, och rapporten slår aldrig ihop dem. Buggar ligger på ingen av
axlarna: det är `/code-review`. Allmän städning är `/simplify`.

Bara användaren startar den (`disable-model-invocation`), för att två underagenter kostar.

## 1. Lås diffen, stanna här och inte inne i två agenter

Användaren committar själv, så det som granskas är oftast det som inte är committat. Kör
kommandona från repots rot.

1. Står en bas i argumentet (`HEAD~3`, en sha): bas = den. Står det `main`: bas =
   `git merge-base main HEAD`, alltså hela branchen. Allt fram till arbetskopian räknas.
2. Annars: bas = `HEAD`.
3. Lista alltid också nya filer med `git ls-files --others --exclude-standard`. De syns inte i
   `git diff`, och agenterna ska läsa dem direkt.
4. Tom diff och inga nya filer → stanna och säg det. Föreslå `HEAD~1` om användaren just
   committat.
5. Lämna ut genererad massa (agenterna ser filerna i `--stat` ändå):

   ```bash
   git diff <bas> -- . ':(exclude)pnpm-lock.yaml' ':(exclude)packages/api-client/openapi.json' \
     ':(exclude)packages/api-client/src/generated' ':(exclude)**/routeTree.gen.ts' \
     ':(exclude)**/Migrations/*.Designer.cs' ':(exclude)**/*ModelSnapshot.cs'
   ```

   Ta bort samma filer ur listan med nya filer.

6. `git diff <bas> --stat` och, om basen är en commit, `git log <bas>..HEAD --oneline`.

## 2. Hitta planen och kortet (Planen-axeln)

Argumentet bestämmer:

- en sökväg → den filen är planen;
- `#12` eller `12` → kanban-kortet är underlaget
  (`gh issue view 12 -R knixan/nathanget-monorepo --comments`);
- `ingen` → hoppa över Planen-axeln; rapporten säger "Planen: hoppades över (ingen plan)";
- tomt → den här sessionens planfil, om plan mode gav en (`~/.claude/plans/<namn>.md`).

Leta också efter kortnumret (om det inte är `ingen`): i planfilen, i commit-meddelandena
(`Closes #12`, `Del av #12`) eller i sessionen. Varken plan eller kort → fråga användaren efter
en sökväg, ett kortnummer eller `ingen`. Både plan och kort → lämna ut båda; planen vinner där
de skiljer sig, och granskaren rapporterar skillnaden.

Plocka aldrig en plan ur `~/.claude/plans/` genom att söka: filerna har slumpade namn och
flera kan nämna samma kort.

## 3. Hitta reglerna (Reglerna-axeln)

- `AGENTS.md` i roten är regelfilen. Lämna ut sökvägen och säg vilka avsnitt som rör diffen
  (§ Gör så här, § Domänregler, § Databas …). Rör diffen `apps/api`: också
  `.claude/skills/dotnet/SKILL.md`. Rör den `apps/mobile`: också `apps/mobile/AGENTS.md`.
- Vad som redan fångas, och därför inte är ett fynd: oxlint, eslint, Prettier, `tsc`,
  `dotnet format`, kompilatorn, testerna (lista dem med
  `git ls-files -co --exclude-standard '*.test.ts' 'apps/api/Nathanget.Tests/*Tests.cs'`) och
  hookarna i `.claude/hooks/`. Lämna ut listan.

## 4. Starta båda granskarna, i ett meddelande

Anropa Agent-verktyget två gånger i SAMMA meddelande, med `subagent_type: "plan-granskare"` och
`subagent_type: "regel-granskare"` (`.claude/agents/`). Finns de inte i listan över agenter
(filerna är nya i sessionen): använd `general-purpose` och be den läsa och följa filen. Ge var
och en BARA:

- diffkommandot, `--stat`-kommandot, listan med nya filer och ev. commit-listan från steg 1;
- sina egna källor: planens sökväg och/eller kortnumret till plan-granskaren; regelfilerna,
  avsnitten och listan över det som redan fångas till regel-granskaren;
- raden: "Starta inga skills och inga agenter: gör granskningen själv."

Aldrig din egen sammanfattning av arbetet, och aldrig den ena granskarens svar till den andra:
poängen är en läsare som inte skrev koden. Med `ingen` startar bara regel-granskaren. Vänta
tills båda svarat.

## 5. Rapport, två block som aldrig slås ihop

```
## Planen
<plan-granskarens rapport, ordagrant eller lätt städad>

## Reglerna
<regel-granskarens rapport, ordagrant eller lätt städad>

**Summering:** Planen N fynd (värst: …) · Reglerna M fynd (värst: …)
```

Ingen vinnare mellan axlarna och ingen omrankning.

## 6. Pröva varje fynd innan du ändrar något

Ett fynd är en ledtråd, inte ett faktum. Per fynd: öppna raderna, kontrollera citatet och
markera ✔ håller · ✘ avvisad (+ varför) · ? ej prövad. Rätta bara ✔. Redovisa varje ✘ med
skälet, släpp aldrig ett i tysthet.

- "inte i planen" är inget fel i sig: nämn det i sammanfattningen och commit-meddelandet, eller
  ta bort det om det kom med av misstag.
- Rätta fynden och stanna. Kör inte om för att "få det rent": Reglerna-axeln är bedömning och
  hittar något nytt varje gång. Kör om bara om diffen vuxit med nya steg.
- Sedan: kontrollerna i steg 3 och därefter steg 6 i `/arbetsflode`.
