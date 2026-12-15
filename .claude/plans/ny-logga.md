# Ny logga för Näthänget

Symbolen visas separat och varumärkesnamnet renderas som riktig text bredvid i webbens sidhuvud.

- Spara den nya, förenklade symbolen som en separat webbtillgång.
- Uppdatera `Logo` så symbolen är dekorativ och namnet är HTML-text.
- Behåll nuvarande lila primärfärg tills turkosa knappar har provats och kontrastkontrollerats.
- Kör webbens relevanta format-, typ- och lintkontroller och prova ändringen visuellt.

Läge: steg 3 av 6 delvis verifierat 2026-12-15. Format och webblint går igenom. En saknad genererad fil i `api-client` stoppar typkontrollen och startsidan. Loggkomponenten är provad separat i Chrome i båda färglägena på 320 px och 1440 px.

API: oförändrat.
Webb: loggkomponenten och en bildtillgång ändras.
Mobil: oförändrad.

Minderåriga: ingen skillnad för 13-åringar, 17-åringar, vuxna eller utloggade; endast varumärkets utseende ändras.
Säkerhet och GDPR: ingen inloggning, persondata eller behörighet påverkas.
Befintlig data: oförändrad; ingen migrering.
Risker: symbolen kan bli otydlig i liten storlek eller ge fel höjd i sidhuvudet. Den gamla tillgången behålls tills förslaget är godkänt.
Verifiering: kontrollera sidhuvudet i ljust och mörkt läge samt att startsideslänken har ett tydligt tillgänglighetsnamn.

Senare: prova turkos som primär knappfärg i både ljust och mörkt tema.
Inte: ändra API, mobil, design-token eller andra komponenter i detta steg.
