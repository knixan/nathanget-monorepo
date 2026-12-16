import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { z } from "zod";

import {
  AVATAR_KEYS,
  calculateAge,
  changePasswordSchema,
  dedupeInterests,
  forgotPasswordSchema,
  loginSchema,
  MAX_INTERESTS,
  MIN_AGE,
  profileSchema,
  registerSchema,
  resetPasswordSchema,
  SWEDISH_COUNTIES,
  verifyEmailSchema,
} from "./index";

/** Första felet för ett fält, som formuläret visar det. */
function fel(schema: z.ZodType, v: object) {
  const result = schema.safeParse(v);
  return result.success ? null : result.error.issues[0]?.message;
}

// Fast "idag" så att testerna inte slutar fungera när åren går.
beforeEach(() => {
  vi.useFakeTimers({ now: new Date(2026, 8, 1, 12) });
});
afterEach(() => {
  vi.useRealTimers();
});

describe("calculateAge", () => {
  it("räknar inte upp förrän födelsedagen passerat", () => {
    expect(calculateAge("2013-09-01", "2026-09-01")).toBe(13); // fyller år idag
    expect(calculateAge("2013-09-02", "2026-09-01")).toBe(12); // fyller år imorgon
  });

  it("född 29 februari fyller år 1 mars när det inte är skottår (som Age.cs)", () => {
    expect(calculateAge("2012-02-29", "2025-02-28")).toBe(12);
    expect(calculateAge("2012-02-29", "2025-03-01")).toBe(13);
  });
});

describe("registerSchema", () => {
  const giltig = {
    username: " Kalle_2011 ",
    firstName: "",
    email: " Kalle@Example.com ",
    password: "hemligt123",
    confirmPassword: "hemligt123",
    birthDate: "2005-01-01",
    sexAssignedAtBirth: "kille",
    acceptTerms: true,
  };

  it("godkänner giltig indata och städar den", () => {
    const result = registerSchema.parse(giltig);
    expect(result.email).toBe("kalle@example.com");
    expect(result.username).toBe("Kalle_2011");
  });

  // Samma texter som i RegistrationRulesTests.cs.
  it.each([
    [{ username: " k " }, "Smeknamnet måste vara minst 2 tecken"],
    [{ username: "a".repeat(31) }, "Smeknamnet får vara högst 30 tecken"],
    [{ username: "kalle anka" }, "Endast bokstäver, siffror samt . _ -"],
    [{ firstName: "a".repeat(51) }, "Förnamnet får vara högst 50 tecken"],
    [{ email: "kalle" }, "Ogiltig e-postadress"],
    [{ password: "kort", confirmPassword: "kort" }, "Lösenordet måste vara minst 8 tecken"],
    [{ confirmPassword: "annat123" }, "Lösenorden matchar inte"],
    [{ birthDate: "" }, "Ange ett giltigt datum"],
    [{ birthDate: "2005-02-30" }, "Ange ett giltigt datum"],
    [{ birthDate: "2026-09-02" }, "Datumet kan inte vara i framtiden"],
    [{ sexAssignedAtBirth: undefined }, "Välj ett alternativ"],
    [{ acceptTerms: false }, "Du måste godkänna villkoren och integritetspolicyn"],
  ])("nekar %o", (change, message) => {
    expect(fel(registerSchema, { ...giltig, ...change })).toBe(message);
  });

  it("släpper in den som fyller MIN_AGE idag, men inte dagen innan", () => {
    const year = 2026 - MIN_AGE;
    expect(fel(registerSchema, { ...giltig, birthDate: `${year}-09-01` })).toBeNull();
    expect(fel(registerSchema, { ...giltig, birthDate: `${year}-09-02` })).toBe(
      "Du måste vara minst 13 år för att gå med",
    );
  });
});

describe("loginSchema", () => {
  it("kräver identifierare och lösenord", () => {
    expect(fel(loginSchema, { identifier: "kalle", password: "x" })).toBeNull();
    expect(fel(loginSchema, { identifier: " ", password: "x" })).toBe("Ange e-post eller smeknamn");
    expect(fel(loginSchema, { identifier: "kalle", password: "" })).toBe("Ange ditt lösenord");
  });
});

describe("verifyEmailSchema", () => {
  it("kräver lösenordet, och smeknamnet bara när fältet visas", () => {
    expect(fel(verifyEmailSchema, { password: "x" })).toBeNull();
    expect(fel(verifyEmailSchema, { password: "" })).toBe("Ange ditt lösenord");
    expect(fel(verifyEmailSchema, { password: "x", username: "" })).toBe(
      "Smeknamnet måste vara minst 2 tecken",
    );
    expect(verifyEmailSchema.parse({ password: "x", username: " Kalle " }).username).toBe("Kalle");
  });
});

describe("lösenord", () => {
  it("glömt lösenord städar e-postadressen", () => {
    expect(forgotPasswordSchema.parse({ email: " Kalle@Example.com " }).email).toBe(
      "kalle@example.com",
    );
    expect(fel(forgotPasswordSchema, { email: "kalle" })).toBe("Ogiltig e-postadress");
  });

  it("nytt lösenord från länken följer samma regel som registreringen", () => {
    expect(
      fel(resetPasswordSchema, { password: "hemligt123", confirmPassword: "hemligt123" }),
    ).toBeNull();
    expect(fel(resetPasswordSchema, { password: "kort", confirmPassword: "kort" })).toBe(
      "Lösenordet måste vara minst 8 tecken",
    );
    expect(
      fel(resetPasswordSchema, { password: "hemligt123", confirmPassword: "hemligt124" }),
    ).toBe("Lösenorden matchar inte");
  });

  it("byta lösenord kräver det nuvarande och ett giltigt nytt", () => {
    const giltig = {
      currentPassword: "gammalt123",
      newPassword: "hemligt123",
      confirmPassword: "hemligt123",
    };
    expect(fel(changePasswordSchema, giltig)).toBeNull();
    expect(fel(changePasswordSchema, { ...giltig, currentPassword: "" })).toBe(
      "Ange ditt nuvarande lösenord",
    );
    expect(
      fel(changePasswordSchema, { ...giltig, newPassword: "kort", confirmPassword: "kort" }),
    ).toBe("Lösenordet måste vara minst 8 tecken");
    expect(fel(changePasswordSchema, { ...giltig, confirmPassword: "annat123" })).toBe(
      "Lösenorden matchar inte",
    );
  });
});

describe("profileSchema", () => {
  const tom = {
    avatar: "",
    city: "",
    county: "",
    bio: "",
    favoriteMusic: "",
    favoriteMovies: "",
    favoriteBooks: "",
    favoriteGames: "",
    interests: [] as string[],
  };

  it("godkänner en tom profil och kända val", () => {
    expect(fel(profileSchema, tom)).toBeNull();
    expect(fel(profileSchema, { ...tom, avatar: "profil1", county: "Skåne län" })).toBeNull();
  });

  it("tar bort dubbletter bland intressen", () => {
    expect(profileSchema.parse({ ...tom, interests: ["A", "a", " B "] }).interests).toEqual([
      "A",
      "B",
    ]);
  });

  it.each([
    [{ avatar: "profil5" }, "Välj ett alternativ"],
    [{ county: "Osloland" }, "Välj ett alternativ"],
    [{ city: "x".repeat(61) }, "Orten får vara högst 60 tecken"],
    [{ bio: "x".repeat(501) }, "Om mig får vara högst 500 tecken"],
    [{ favoriteMusic: "x".repeat(121) }, "Max 120 tecken"],
    [{ interests: ["x".repeat(31)] }, "Max 30 tecken per intresse"],
    [
      { interests: Array.from({ length: MAX_INTERESTS + 1 }, (_, i) => `i${i}`) },
      "Max 15 intressen",
    ],
  ])("nekar ogiltiga värden %#", (change, message) => {
    expect(fel(profileSchema, { ...tom, ...change })).toBe(message);
  });
});

it("valen innehåller inte det tomma alternativet", () => {
  expect(AVATAR_KEYS).toEqual(["profil1", "profil2", "profil3", "profil4", "profil6"]);
  expect(SWEDISH_COUNTIES).toHaveLength(21);
});

it("dedupeInterests trimmar, tar bort tomma och behåller ordningen", () => {
  expect(dedupeInterests(["  Skate  ", "", "   ", "skate", "Foto"])).toEqual(["Skate", "Foto"]);
});
