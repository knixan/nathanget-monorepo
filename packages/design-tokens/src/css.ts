import { colors, fonts, radius, type ColorName } from "./index";

const FONT_FALLBACK = "ui-sans-serif, system-ui, sans-serif";

const colorNames = Object.keys(colors.light) as ColorName[];

/** cardForeground → card-foreground */
const kebab = (name: string) => name.replace(/[A-Z]/g, (c) => `-${c.toLowerCase()}`);

const rem = (px: number) => `${px / 16}rem`;

const block = (selector: string, lines: string[]) =>
  `${selector} {\n${lines.map((line) => `  ${line}\n`).join("")}}\n`;

const colorVariables = (theme: Record<ColorName, string>) =>
  colorNames.map((name) => `--${kebab(name)}: ${theme[name]};`);

/** Webbens tema som CSS-variabler, kopplade till Tailwind via `@theme`. */
export function createThemeCss(): string {
  return [
    "/* GENERERAD ur src/index.ts – redigera inte. Kör: pnpm --filter @nathanget/design-tokens generate */\n",
    block(":root", [`--radius: ${rem(radius.lg)};`, ...colorVariables(colors.light)]),
    block(".dark", colorVariables(colors.dark)),
    block("@theme inline", [
      ...Object.entries(fonts).map(
        ([name, family]) => `--font-${name}: "${family}", ${FONT_FALLBACK};`,
      ),
      ...Object.entries(radius).map(([name, px]) => `--radius-${name}: ${rem(px)};`),
      ...colorNames.map((name) => `--color-${kebab(name)}: var(--${kebab(name)});`),
    ]),
  ].join("\n");
}
