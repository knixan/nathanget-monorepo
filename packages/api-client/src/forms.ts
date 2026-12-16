import { z } from "zod";

import {
  ChangePasswordBody,
  ForgotPasswordBody,
  LoginBody,
  RegisterBody,
  ResetPasswordBody,
  UpdateMyProfileBody,
  VerifyEmailBody,
  updateMyProfileBodyBioMax,
  updateMyProfileBodyInterestsItemMax,
  updateMyProfileBodyInterestsMax,
} from "./generated/endpoints";
import {
  MIN_AGE,
  PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES,
  PASSWORD_RESET_LINK_MINUTES,
  PENDING_REGISTRATION_DAYS,
  VERIFICATION_EMAIL_COOLDOWN_MINUTES,
} from "./generated/limits";
import "./messages";

// Formulärens scheman: de genererade från backenden plus det som bara finns i ett formulär
// (bekräfta lösenord, trimma, godkänn villkoren). Skriv aldrig in en gräns här – den ändras
// i C# (Rules/) och kommer hit med `pnpm generate:api`.

export {
  MIN_AGE,
  PASSWORD_RESET_EMAIL_COOLDOWN_MINUTES,
  PASSWORD_RESET_LINK_MINUTES,
  PENDING_REGISTRATION_DAYS,
  VERIFICATION_EMAIL_COOLDOWN_MINUTES,
};

/** Hur ofta man kan få en ny bekräftelselänk, för texten "högst en per …". */
export const verificationEmailCooldownText =
  VERIFICATION_EMAIL_COOLDOWN_MINUTES === 1
    ? "minut"
    : `${VERIFICATION_EMAIL_COOLDOWN_MINUTES} minuter`;
export const MAX_BIO_LENGTH = updateMyProfileBodyBioMax;
export const MAX_INTERESTS = updateMyProfileBodyInterestsMax;
export const MAX_INTEREST_LENGTH = updateMyProfileBodyInterestsItemMax;

export const sexAssignedAtBirthValues = RegisterBody.shape.sexAssignedAtBirth.options;

type NotEmpty<T> = Exclude<T, "">;
const notEmpty = <T extends string>(value: T): value is NotEmpty<T> => value !== "";

/** Nycklar för de valbara profilbilderna (assets i apps/web/src/assets/profilbilder). */
export const AVATAR_KEYS = UpdateMyProfileBody.shape.avatar.options.filter(notEmpty);
export type AvatarKey = (typeof AVATAR_KEYS)[number];

/** Sveriges 21 län. */
export const SWEDISH_COUNTIES = UpdateMyProfileBody.shape.county.options.filter(notEmpty);

/** Dagens datum hos användaren som `YYYY-MM-DD` (toISOString hade gett datumet i UTC). */
export function toDateString(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/**
 * Ålder i hela år, räknat bara på kalenderdatum (`YYYY-MM-DD`) – samma som Age.cs.
 * Bara till för att visa felet direkt i formuläret; servern avgör.
 */
export function calculateAge(birthDate: string, today: string = toDateString(new Date())): number {
  const age = Number(today.slice(0, 4)) - Number(birthDate.slice(0, 4));
  // "MM-DD" går att jämföra som text.
  return today.slice(5) >= birthDate.slice(5) ? age : age - 1;
}

/** Ta bort tomma värden och dubbletter (skiftlägesokänsligt), behåll ordningen. */
export function dedupeInterests(interests: string[]): string[] {
  const seen = new Set<string>();
  return interests
    .map((raw) => raw.trim())
    .filter((value) => {
      const key = value.toLowerCase();
      if (!value || seen.has(key)) return false;
      seen.add(key);
      return true;
    });
}

const trimmed = <T extends z.ZodType<unknown, string>>(schema: T) => z.string().trim().pipe(schema);

const register = RegisterBody.shape;

export const registerSchema = z
  .object({
    username: trimmed(register.username),
    firstName: trimmed(register.firstName.unwrap().unwrap()),
    email: z.string().trim().toLowerCase().pipe(register.email),
    password: register.password,
    confirmPassword: z.string(),
    birthDate: register.birthDate
      .refine((v) => v <= toDateString(new Date()), {
        error: "Datumet kan inte vara i framtiden",
        abort: true,
      })
      .refine(
        (v) => calculateAge(v) >= MIN_AGE,
        `Du måste vara minst ${MIN_AGE} år för att gå med`,
      ),
    sexAssignedAtBirth: register.sexAssignedAtBirth,
    acceptTerms: register.acceptTerms.refine(
      (v) => v,
      "Du måste godkänna villkoren och integritetspolicyn",
    ),
  })
  .refine((d) => d.password === d.confirmPassword, {
    message: "Lösenorden matchar inte",
    path: ["confirmPassword"],
  });

export type RegisterInput = z.infer<typeof registerSchema>;

/** Det som skickas till servern: utan det bekräftade lösenordet. */
export function toRegisterRequest({ confirmPassword: _, ...input }: RegisterInput) {
  return { ...input, firstName: input.firstName || null } satisfies z.infer<typeof RegisterBody>;
}

/** Inloggning sker med e-post eller smeknamn. */
export const loginSchema = z.object({
  identifier: trimmed(LoginBody.shape.identifier),
  password: LoginBody.shape.password,
});

export type LoginInput = z.infer<typeof loginSchema>;

/**
 * Bekräfta e-postadressen: lösenordet från registreringen. `username` är med bara när det
 * man valde hann bli upptaget (servern svarar 409).
 */
export const verifyEmailSchema = z.object({
  password: VerifyEmailBody.shape.password,
  username: trimmed(VerifyEmailBody.shape.username.unwrap().unwrap()).optional(),
});

export type VerifyEmailInput = z.infer<typeof verifyEmailSchema>;

const passwordsMatch = {
  message: "Lösenorden matchar inte",
  path: ["confirmPassword"],
};

/** "Glömt lösenordet?": bara e-postadressen. */
export const forgotPasswordSchema = z.object({
  email: z.string().trim().toLowerCase().pipe(ForgotPasswordBody.shape.email),
});

export type ForgotPasswordInput = z.infer<typeof forgotPasswordSchema>;

/** Nytt lösenord från länken i mejlet. Token kommer från adressen, inte från formuläret. */
export const resetPasswordSchema = z
  .object({
    password: ResetPasswordBody.shape.password,
    confirmPassword: z.string(),
  })
  .refine((d) => d.password === d.confirmPassword, passwordsMatch);

export type ResetPasswordInput = z.infer<typeof resetPasswordSchema>;

/** Byta lösenord i Inställningar. */
export const changePasswordSchema = z
  .object({
    currentPassword: ChangePasswordBody.shape.currentPassword,
    newPassword: ChangePasswordBody.shape.newPassword,
    confirmPassword: z.string(),
  })
  .refine((d) => d.newPassword === d.confirmPassword, passwordsMatch);

export type ChangePasswordInput = z.infer<typeof changePasswordSchema>;

const profile = UpdateMyProfileBody.shape;

export const profileSchema = z.object({
  avatar: profile.avatar,
  city: trimmed(profile.city),
  county: profile.county,
  bio: trimmed(profile.bio),
  favoriteMusic: trimmed(profile.favoriteMusic),
  favoriteMovies: trimmed(profile.favoriteMovies),
  favoriteBooks: trimmed(profile.favoriteBooks),
  favoriteGames: trimmed(profile.favoriteGames),
  interests: z.array(z.string()).transform(dedupeInterests).pipe(profile.interests),
});

export type ProfileInput = z.infer<typeof profileSchema>;
