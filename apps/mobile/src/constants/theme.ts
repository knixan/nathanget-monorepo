/**
 * Färger, rundningar och typsnittsval kommer från packages/design-tokens och delas med webben.
 * Ändra dem där, inte här.
 */

import { colors, radius, type ColorName } from "@nathanget/design-tokens";
import { Platform } from "react-native";

export const Colors = colors;
export const Radius = radius;
export type ThemeColor = ColorName;

// I React Native är varje vikt ett eget typsnitt. Familjerna ska vara samma som
// `fonts` i design-tokens, och filerna laddas i src/app/_layout.tsx.
// Undantag tills vidare: webben har bytt rubriktypsnitt till Exo 2 (#72), men
// mobilen har kvar Space Grotesk tills det görs på ett eget kort.
export const Fonts = {
  sans: "Inter_400Regular",
  sansMedium: "Inter_500Medium",
  sansBold: "Inter_700Bold",
  display: "SpaceGrotesk_400Regular",
  displayBold: "SpaceGrotesk_700Bold",
  mono: Platform.select({ ios: "ui-monospace", android: "monospace", web: "monospace" }),
} as const;

export const Spacing = {
  half: 2,
  one: 4,
  two: 8,
  three: 16,
  four: 24,
  five: 32,
  six: 64,
} as const;

export const BottomTabInset = 0;
export const MaxContentWidth = 800;
