import { expect, test } from "vitest";
import { createThemeCss } from "./css";

// Misslyckas om någon ändrat index.ts utan att generera om, eller redigerat theme.css för hand.
// `pnpm --filter @nathanget/design-tokens generate` skriver om filen.
test("theme.css stämmer med designvärdena i index.ts", async () => {
  await expect(createThemeCss()).toMatchFileSnapshot("../theme.css");
});
