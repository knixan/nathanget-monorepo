import { describe, expect, test } from "vitest";

import { colors, type ColorName } from "./index";

/** Relativ luminans enligt WCAG 2.2: https://www.w3.org/TR/WCAG22/#dfn-relative-luminance */
function luminance(hex: string) {
  const channel = (start: number) => {
    const c = parseInt(hex.slice(start, start + 2), 16) / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(1) + 0.7152 * channel(3) + 0.0722 * channel(5);
}

function contrast(a: string, b: string) {
  const la = luminance(a);
  const lb = luminance(b);
  return (Math.max(la, lb) + 0.05) / (Math.min(la, lb) + 0.05);
}

// [text, bakgrund] – varje par som används för brödtext måste klara AA (4,5:1).
const pairs: [ColorName, ColorName][] = [
  ["foreground", "background"],
  ["cardForeground", "card"],
  ["mutedForeground", "background"],
  ["mutedForeground", "card"],
  ["primaryForeground", "primary"],
  ["cyanForeground", "cyan"],
  ["warningForeground", "warning"],
  ["cyan", "background"],
  ["primary", "background"],
  ["warning", "background"],
  ["destructive", "background"],
  // Felmeddelanden, länkar och hjälptext ligger oftast på kort, inte på bakgrunden.
  ["destructive", "card"],
  ["primary", "card"],
  ["mutedForeground", "muted"],
  ["mutedForeground", "accent"],
  ["noteForeground", "noteCyan"],
  ["noteForeground", "notePink"],
  ["noteForeground", "noteYellow"],
  ["noteForeground", "noteLavender"],
  ["noteForeground", "noteMint"],
  ["noteForeground", "notePeach"],
];

describe("kontrast", () => {
  test.each(pairs)("%s går att läsa på %s", (text, background) => {
    expect(contrast(colors[text], colors[background])).toBeGreaterThanOrEqual(4.5);
  });

  test("räknar rätt: svart på vitt är 21:1", () => {
    expect(contrast("#000000", "#ffffff")).toBeCloseTo(21);
  });
});
