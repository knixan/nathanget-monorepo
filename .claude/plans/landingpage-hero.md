# Ny hero-bild på landningssidan

## Kortversion

Användaren får samma skogsscen, klotterplank, lappar, grillplats, färger och bildkomposition, men alla synliga karaktärer får nya, egna utseenden.

- `apps/web/src/assets/hero-v2.webp`: ny bred desktopbild med omgjord ensemble.
- `apps/web/src/assets/hero-mobile-v2.webp`: mobilutsnitt från samma nya motiv.
- `apps/web/src/components/hero.tsx`: byt bildreferenser, precisera alt-texten och skydda motivet mot för hård beskärning i smala datorfönster.
- Verifiera format, typkontroll och landningssidan i desktop- och mobilbredd.

Läge: steg 4 av 6 pågår. Bilden är granskad i Chrome vid 320, 390, 1 024 och 1 440 px den 14 december 2026. Väntar på användarens visuella bekräftelse.

## Delarna

- API: oförändrat.
- Webb: nya hero-bilder och justerat utsnitt för smala datorfönster.
- Mobil: oförändrat.

## Karaktärer

Sex tjejer: två blonda med tuff respektive gullig stil, två mörkhåriga varav en med mörk hy, en rödhårig och en med rosalila hår. Fem killar: två blonda varav den grövre har solglasögon, två mörkhåriga varav en med mörk hy och en rödhårig.

## Minderåriga

En 13-åring, en 17-åring, en vuxen och en utloggad användare ser samma dekorativa landningsbild. Bilden visar en trygg, gemensam samlingsplats och tillför inga namn, profiler, kontaktuppgifter eller kontaktvägar mellan vuxna och minderåriga.

## Säkerhet och GDPR

Ingen inloggning, behörighet, persondata eller API-data påverkas. De nya karaktärerna är påhittade och ska inte efterlikna verkliga personer eller etablerade Lunarstorm-karaktärer.

## Befintlig data

Ingen data eller databas påverkas. Ingen migrering behövs.

## Risker

- Ett nytt motiv kan ge sämre läsbarhet under desktoptexten; vänstersidan ska därför behålla sitt mörka lugna område.
- Mobilutsnittet kan kapa planket eller personer; ett separat utsnitt skapas och granskas.
- Bildgenerering kan förändra miljön; prompten låser skog, plank, lappar, eld, färgpalett och grundkomposition.

## Verifiering

- Kör relevanta webbkontroller samt repo-kontrollerna enligt `AGENTS.md` i proportion till ändringen.
- Öppna `/` i desktop- och mobilbredd och kontrollera läsbarhet, beskärning, konsol och bildladdning.
- Visa skärmbilder för användaren och be om visuell bekräftelse.
- Formatkontroll, typkontroll, lint och webbbygge passerade. API-testerna hindrades av otillgänglig Docker och nekad åtkomst till Windows händelselogg. Webbläsarkontrollen kördes utloggad med API:t avstängt.
