// Genereras av scripts/generate-limits.mjs – redigera inte.

/** Lägsta tillåtna ålder för att skapa ett konto på Näthänget. */
export const MIN_AGE = 13;

/** Så många dagar gäller bekräftelselänken. Sedan raderas registreringen. */
export const PENDING_REGISTRATION_DAYS = 7;

/** Minsta antal minuter mellan två bekräftelsemejl till samma adress. */
export const VERIFICATION_EMAIL_COOLDOWN_MINUTES = 1;

/** Så många minuter gäller länken för att välja ett nytt lösenord. */
export const PASSWORD_RESET_LINK_MINUTES = 60;

/** Minsta antal minuter mellan två mejl med en länk för nytt lösenord till samma adress. */
export const PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES = 5;
