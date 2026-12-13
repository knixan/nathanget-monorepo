// Åldersgränsen går inte att uttrycka i OpenAPI, så backenden skickar den som "x-min-age"
// på birthDate (se OpenApiContract.cs). Orval hoppar över den – här blir den en konstant.
import { readFileSync, writeFileSync } from "node:fs";

const openapi = JSON.parse(readFileSync(new URL("../openapi.json", import.meta.url), "utf8"));
const minAge = openapi.components.schemas.RegisterRequest.properties.birthDate["x-min-age"];
if (!Number.isInteger(minAge)) throw new Error("x-min-age saknas i openapi.json");

writeFileSync(
  new URL("../src/generated/min-age.ts", import.meta.url),
  `/** Lägsta tillåtna ålder för att skapa ett konto på Näthänget. */\nexport const MIN_AGE = ${minAge};\n`,
);
