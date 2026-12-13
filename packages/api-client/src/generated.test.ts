import { execFileSync } from "node:child_process";
import { createRequire } from "node:module";
import path from "node:path";
import { expect, test } from "vitest";

import openapi from "../openapi.json";
import { MIN_AGE } from "./generated/min-age";

// Att openapi.json stämmer med C#-koden kontrolleras i OpenApiTests (apps/api).
// Här kontrolleras nästa steg: att src/generated stämmer med openapi.json.
const hint = "src/generated är inaktuell – kör `pnpm generate:api` i repo-roten";

test("de genererade schemana stämmer med openapi.json", () => {
  const packageJson = createRequire(import.meta.url).resolve("orval/package.json");
  const orval = path.join(path.dirname(packageJson), "dist/bin/orval.mjs");
  expect(
    () => execFileSync(process.execPath, [orval, "--config", "orval.config.ts", "--outdated"]),
    hint,
  ).not.toThrow();
}, 60_000);

test("MIN_AGE stämmer med openapi.json", () => {
  const { birthDate } = openapi.components.schemas.RegisterRequest.properties;
  expect(MIN_AGE, hint).toBe(birthDate["x-min-age"]);
});
