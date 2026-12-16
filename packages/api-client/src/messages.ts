import { z } from "zod";

/** Fältens namn i feltexterna, samma som i RegistrationRules.cs och ProfileRules.cs. */
const labels: Record<string, string> = {
  username: "Smeknamnet",
  firstName: "Förnamnet",
  password: "Lösenordet",
  newPassword: "Lösenordet",
  city: "Orten",
  bio: "Om mig",
};

/**
 * Svenska feltexter för de genererade schemana. Gränserna (minst 8 tecken osv.) kommer från
 * schemat, så texten kan aldrig säga något annat än regeln.
 */
export const swedishErrors: z.core.$ZodErrorMap = (issue) => {
  // Intressen har ett index sist i sökvägen: ["interests", 3].
  const path = issue.path ?? [];
  const isItem = typeof path.at(-1) === "number";
  const field = String(path.at(isItem ? -2 : -1) ?? "");
  const label = labels[field];

  switch (issue.code) {
    case "too_small":
      if (field === "identifier") return "Ange e-post eller smeknamn";
      if (issue.origin !== "string") return undefined;
      if (field === "password" && issue.minimum === 1) return "Ange ditt lösenord";
      if (field === "currentPassword") return "Ange ditt nuvarande lösenord";
      if (issue.minimum === 1) return isItem ? "Tomt intresse" : "Fyll i fältet";
      return `${label ?? "Texten"} måste vara minst ${issue.minimum} tecken`;
    case "too_big":
      if (issue.origin === "array") return `Max ${issue.maximum} intressen`;
      if (issue.origin !== "string") return undefined;
      if (isItem) return `Max ${issue.maximum} tecken per intresse`;
      return label
        ? `${label} får vara högst ${issue.maximum} tecken`
        : `Max ${issue.maximum} tecken`;
    case "invalid_format":
      if (issue.format === "email") return "Ogiltig e-postadress";
      if (issue.format === "date") return "Ange ett giltigt datum";
      if (field === "username") return "Endast bokstäver, siffror samt . _ -";
      return undefined;
    case "invalid_value":
      return "Välj ett alternativ";
    default:
      return undefined;
  }
};

// Global inställning i zod: gäller alla scheman i appen som inte har en egen text.
z.config({ customError: swedishErrors });
