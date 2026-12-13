/**
 * Näthängets designvärden – den enda platsen där färger, rundningar och typsnitt
 * bestäms. Mobilen importerar dem härifrån. Webben läser `theme.css`, som genereras
 * ur den här filen: kör `pnpm --filter @nathanget/design-tokens generate` efter en ändring.
 *
 * Namnen följer shadcn: `card` är en yta och `cardForeground` texten som ligger på den.
 */

const light = {
  background: "#f8fafc",
  foreground: "#050914",
  card: "#ffffff",
  cardForeground: "#050914",
  popover: "#ffffff",
  popoverForeground: "#050914",
  primary: "#7c3aed",
  primaryForeground: "#f8fafc",
  secondary: "#f1f5f9",
  secondaryForeground: "#0b1222",
  muted: "#f1f5f9",
  mutedForeground: "#64748b",
  accent: "#f5f3ff",
  accentForeground: "#6d28d9",
  cyan: "#0891b2",
  cyanForeground: "#f8fafc",
  warning: "#db2777",
  warningForeground: "#f8fafc",
  destructive: "#db2777",
  border: "#e2e8f0",
  input: "#e2e8f0",
  ring: "#8b5cf6",
};

export type ColorName = keyof typeof light;

// Record<ColorName, …>: glöms en färg i ett av temana blir det ett typfel.
const dark: Record<ColorName, string> = {
  background: "#050914",
  foreground: "#f1f5f9",
  card: "#10182a",
  cardForeground: "#f1f5f9",
  popover: "#10182a",
  popoverForeground: "#f1f5f9",
  primary: "#8b5cf6",
  primaryForeground: "#f1f5f9",
  secondary: "#0b1222",
  secondaryForeground: "#f1f5f9",
  muted: "#0b1222",
  mutedForeground: "#94a3b8",
  accent: "#10182a",
  accentForeground: "#a78bfa",
  cyan: "#22d3ee",
  cyanForeground: "#050914",
  warning: "#ec4899",
  warningForeground: "#f1f5f9",
  destructive: "#ec4899",
  border: "#28304a",
  input: "#28304a",
  ring: "#8b5cf6",
};

export const colors = { light, dark };

/** Rundade hörn i pixlar. Blir rem i webben (16 px = 1rem). */
export const radius = { sm: 6, md: 8, lg: 10, xl: 14 };

/**
 * Typsnittsfamiljer: `sans` för brödtext, `display` för rubriker.
 * Typsnittsfilerna laddas i varje app: `apps/web/index.html` och
 * `apps/mobile/src/app/_layout.tsx`. Byter du typsnitt ska de ändras också.
 */
export const fonts = { sans: "Inter", display: "Space Grotesk" };
