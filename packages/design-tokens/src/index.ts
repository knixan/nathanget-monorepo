/**
 * Näthängets designvärden – den enda platsen där färger, rundningar och typsnitt
 * bestäms. Mobilen importerar dem härifrån. Webben läser `theme.css`, som genereras
 * ur den här filen: kör `pnpm --filter @nathanget/design-tokens generate` efter en ändring.
 *
 * Namnen följer shadcn: `card` är en yta och `cardForeground` texten som ligger på den.
 *
 * Det finns bara ett tema, det mörka: "80-tal möter framtiden" (#72). Färgerna har fasta roller:
 * - `primary` (bärnstensgul) – huvudknappen, det man ska klicka på
 * - `cyan` och `ring` – var du är (aktiv meny) och fokus
 * - `warning` (rosa) – dekoration (ramar, sol) och påpekanden
 * - `destructive` (röd) – bara fara: fel, rapportera, radera
 * - `note*` – klisterlapparna, alltid med `noteForeground` som text
 */
export const colors = {
  background: "#0d0a1f",
  foreground: "#f3eeff",
  card: "#161130",
  cardForeground: "#f3eeff",
  popover: "#161130",
  popoverForeground: "#f3eeff",
  primary: "#ffb02e",
  primaryForeground: "#1a1206",
  secondary: "#1d1838",
  secondaryForeground: "#f3eeff",
  muted: "#1d1838",
  mutedForeground: "#a8a1cc",
  accent: "#231c46",
  accentForeground: "#f3eeff",
  cyan: "#22d3ee",
  cyanForeground: "#0d0a1f",
  warning: "#ff4fa3",
  warningForeground: "#0d0a1f",
  destructive: "#ff5c5c",
  border: "#2f2858",
  input: "#2f2858",
  ring: "#22d3ee",
  noteCyan: "#8ee6f2",
  notePink: "#f9a8cf",
  noteYellow: "#fbe38a",
  noteLavender: "#c9b8fb",
  noteMint: "#9cefd8",
  notePeach: "#fdbb9b",
  noteForeground: "#1a1033",
};

export type ColorName = keyof typeof colors;

/** Rundade hörn i pixlar. Blir rem i webben (16 px = 1rem). */
export const radius = { sm: 6, md: 8, lg: 10, xl: 14 };

/**
 * Typsnittsfamiljer: `sans` för brödtext, `display` för rubriker.
 * Typsnittsfilerna laddas i varje app: `apps/web/index.html` och
 * `apps/mobile/src/app/_layout.tsx`. Byter du typsnitt ska de ändras också.
 * Undantag: mobilen har kvar Space Grotesk som rubriktypsnitt tills vidare.
 */
export const fonts = { sans: "Inter", display: "Exo 2" };
