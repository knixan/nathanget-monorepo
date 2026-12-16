// Gränser som inte går att uttrycka i ett zod-schema skickar backenden som egna nycklar i
// openapi.json (se OpenApiContract.cs): åldersgränsen som "x-min-age" på birthDate och övriga
// som "x-limits" på dokumentet. Orval hoppar över dem – här blir de konstanter.
import { readFileSync, writeFileSync } from "node:fs";

const openapi = JSON.parse(readFileSync(new URL("../openapi.json", import.meta.url), "utf8"));

function integer(value, name) {
  if (!Number.isInteger(value)) throw new Error(`${name} saknas i openapi.json`);
  return value;
}

const minAge = integer(
  openapi.components.schemas.RegisterRequest.properties.birthDate["x-min-age"],
  "x-min-age",
);
const limits = openapi["x-limits"] ?? {};
const pendingDays = integer(limits.pendingRegistrationDays, "x-limits.pendingRegistrationDays");
const cooldownMinutes = integer(
  limits.verificationEmailCooldownMinutes,
  "x-limits.verificationEmailCooldownMinutes",
);
const resetLinkMinutes = integer(
  limits.passwordResetLinkMinutes,
  "x-limits.passwordResetLinkMinutes",
);
const resetCooldownMinutes = integer(
  limits.passwordResetEmailCooldownMinutes,
  "x-limits.passwordResetEmailCooldownMinutes",
);

writeFileSync(
  new URL("../src/generated/limits.ts", import.meta.url),
  `// Genereras av scripts/generate-limits.mjs – redigera inte.

/** Lägsta tillåtna ålder för att skapa ett konto på Näthänget. */
export const MIN_AGE = ${minAge};

/** Så många dagar gäller bekräftelselänken. Sedan raderas registreringen. */
export const PENDING_REGISTRATION_DAYS = ${pendingDays};

/** Minsta antal minuter mellan två bekräftelsemejl till samma adress. */
export const VERIFICATION_EMAIL_COOLDOWN_MINUTES = ${cooldownMinutes};

/** Så många minuter gäller länken för att välja ett nytt lösenord. */
export const PASSWORD_RESET_LINK_MINUTES = ${resetLinkMinutes};

/** Minsta antal minuter mellan två mejl med en länk för nytt lösenord till samma adress. */
export const PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES = ${resetCooldownMinutes};
`,
);
