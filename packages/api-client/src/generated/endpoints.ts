import * as zod from "zod";

/**
 * @summary Kontrollerar att API:t och databasen svarar
 */
export const HealthResponse = zod.unknown();

/**
 * @summary Byter lösenord och loggar ut alla andra inloggningar
 */
export const changePasswordBodyCurrentPasswordMin = 1;

export const changePasswordBodyNewPasswordMin = 8;
export const changePasswordBodyNewPasswordMax = 128;

export const ChangePasswordBody = zod.object({
  currentPassword: zod.string().min(changePasswordBodyCurrentPasswordMin),
  newPassword: zod
    .string()
    .min(changePasswordBodyNewPasswordMin)
    .max(changePasswordBodyNewPasswordMax),
});

export const ChangePasswordResponse = zod.void();

/**
 * @summary Sparar en registrering och skickar ett mejl – samma svar oavsett om adressen har ett konto
 */
export const registerBodyUsernameMin = 2;
export const registerBodyUsernameMax = 30;

export const registerBodyUsernameRegExp = new RegExp("^[a-zA-Z0-9_.-]+$");
export const registerBodyEmailMax = 254;

export const registerBodyPasswordMin = 8;
export const registerBodyPasswordMax = 128;

export const registerBodyFirstNameMax = 50;

export const RegisterBody = zod.object({
  username: zod
    .string()
    .min(registerBodyUsernameMin)
    .max(registerBodyUsernameMax)
    .regex(registerBodyUsernameRegExp),
  email: zod.email().max(registerBodyEmailMax),
  password: zod.string().min(registerBodyPasswordMin).max(registerBodyPasswordMax),
  birthDate: zod.iso.date(),
  sexAssignedAtBirth: zod.enum(["tjej", "kille"]),
  acceptTerms: zod.boolean(),
  firstName: zod.string().max(registerBodyFirstNameMax).nullish(),
});

export const RegisterResponse = zod.void();

/**
 * @summary Bekräftar e-postadressen med länken och lösenordet, skapar kontot och loggar in
 */
export const verifyEmailBodyPasswordMin = 1;

export const verifyEmailBodyUsernameMin = 2;
export const verifyEmailBodyUsernameMax = 30;

export const verifyEmailBodyUsernameRegExp = new RegExp("^[a-zA-Z0-9_.-]+$");

export const VerifyEmailBody = zod.object({
  token: zod.string(),
  password: zod.string().min(verifyEmailBodyPasswordMin),
  username: zod
    .string()
    .min(verifyEmailBodyUsernameMin)
    .max(verifyEmailBodyUsernameMax)
    .regex(verifyEmailBodyUsernameRegExp)
    .nullish(),
});

export const VerifyEmailResponse = zod.void();

/**
 * @summary Skickar en ny verifieringslänk – samma svar oavsett om kontot finns
 */
export const resendVerificationBodyEmailMax = 254;

export const ResendVerificationBody = zod.object({
  email: zod.email().max(resendVerificationBodyEmailMax),
});

export const ResendVerificationResponse = zod.void();

/**
 * @summary Loggar in webben (cookie) med e-post eller smeknamn
 */
export const loginBodyIdentifierMin = 1;

export const loginBodyPasswordMin = 1;

export const LoginBody = zod.object({
  identifier: zod.string().min(loginBodyIdentifierMin),
  password: zod.string().min(loginBodyPasswordMin),
});

export const LoginResponse = zod.object({
  id: zod.uuid(),
  username: zod.string(),
  displayUsername: zod.string(),
  firstName: zod.string().nullable(),
});

/**
 * @summary Skickar en länk för att välja nytt lösenord – samma svar oavsett om adressen har ett konto
 */
export const forgotPasswordBodyEmailMax = 254;

export const ForgotPasswordBody = zod.object({
  email: zod.email().max(forgotPasswordBodyEmailMax),
});

export const ForgotPasswordResponse = zod.void();

/**
 * @summary Väljer ett nytt lösenord med länken från mejlet och loggar ut alla inloggningar
 */
export const resetPasswordBodyPasswordMin = 8;
export const resetPasswordBodyPasswordMax = 128;

export const ResetPasswordBody = zod.object({
  token: zod.string(),
  password: zod.string().min(resetPasswordBodyPasswordMin).max(resetPasswordBodyPasswordMax),
});

export const ResetPasswordResponse = zod.void();

/**
 * @summary Loggar in mobilen (token) med e-post eller smeknamn
 */
export const createTokenBodyIdentifierMin = 1;

export const createTokenBodyPasswordMin = 1;

export const CreateTokenBody = zod.object({
  identifier: zod.string().min(createTokenBodyIdentifierMin),
  password: zod.string().min(createTokenBodyPasswordMin),
});

export const CreateTokenResponse = zod.object({
  tokenType: zod.string().nullish(),
  accessToken: zod.string(),
  expiresIn: zod.int(),
  refreshToken: zod.string(),
});

/**
 * @summary Den inloggade användaren
 */
export const GetSessionResponse = zod.object({
  id: zod.uuid(),
  username: zod.string(),
  displayUsername: zod.string(),
  firstName: zod.string().nullable(),
});

/**
 * @summary Byter ett refresh-token mot nya tokens
 */
export const RefreshTokenBody = zod.object({
  refreshToken: zod.string(),
});

export const RefreshTokenResponse = zod.object({
  tokenType: zod.string().nullish(),
  accessToken: zod.string(),
  expiresIn: zod.int(),
  refreshToken: zod.string(),
});

/**
 * @summary Loggar ut webben (mobilen slänger sina tokens själv)
 */
export const LogoutResponse = zod.void();

/**
 * @summary Den inloggades egen profil
 */
export const GetMyProfileResponse = zod.object({
  id: zod.uuid(),
  username: zod.string(),
  displayUsername: zod.string(),
  firstName: zod.string().nullable(),
  avatar: zod.string().nullable(),
  city: zod.string().nullable(),
  county: zod.string().nullable(),
  bio: zod.string().nullable(),
  favoriteMusic: zod.string().nullable(),
  favoriteMovies: zod.string().nullable(),
  favoriteBooks: zod.string().nullable(),
  favoriteGames: zod.string().nullable(),
  interests: zod.array(zod.string()),
});

/**
 * @summary Sparar den egna profilen
 */
export const updateMyProfileBodyCityMax = 60;

export const updateMyProfileBodyBioMax = 500;

export const updateMyProfileBodyFavoriteMusicMax = 120;

export const updateMyProfileBodyFavoriteMoviesMax = 120;

export const updateMyProfileBodyFavoriteBooksMax = 120;

export const updateMyProfileBodyFavoriteGamesMax = 120;

export const updateMyProfileBodyInterestsItemMin = 1;
export const updateMyProfileBodyInterestsItemMax = 30;

export const updateMyProfileBodyInterestsMax = 15;

export const UpdateMyProfileBody = zod.object({
  avatar: zod.enum(["", "profil1", "profil2", "profil3", "profil4", "profil6"]),
  city: zod.string().max(updateMyProfileBodyCityMax),
  county: zod.enum([
    "",
    "Blekinge län",
    "Dalarnas län",
    "Gotlands län",
    "Gävleborgs län",
    "Hallands län",
    "Jämtlands län",
    "Jönköpings län",
    "Kalmar län",
    "Kronobergs län",
    "Norrbottens län",
    "Skåne län",
    "Stockholms län",
    "Södermanlands län",
    "Uppsala län",
    "Värmlands län",
    "Västerbottens län",
    "Västernorrlands län",
    "Västmanlands län",
    "Västra Götalands län",
    "Örebro län",
    "Östergötlands län",
  ]),
  bio: zod.string().max(updateMyProfileBodyBioMax),
  favoriteMusic: zod.string().max(updateMyProfileBodyFavoriteMusicMax),
  favoriteMovies: zod.string().max(updateMyProfileBodyFavoriteMoviesMax),
  favoriteBooks: zod.string().max(updateMyProfileBodyFavoriteBooksMax),
  favoriteGames: zod.string().max(updateMyProfileBodyFavoriteGamesMax),
  interests: zod
    .array(
      zod
        .string()
        .min(updateMyProfileBodyInterestsItemMin)
        .max(updateMyProfileBodyInterestsItemMax),
    )
    .max(updateMyProfileBodyInterestsMax),
});

export const UpdateMyProfileResponse = zod.object({
  id: zod.uuid(),
  username: zod.string(),
  displayUsername: zod.string(),
  firstName: zod.string().nullable(),
  avatar: zod.string().nullable(),
  city: zod.string().nullable(),
  county: zod.string().nullable(),
  bio: zod.string().nullable(),
  favoriteMusic: zod.string().nullable(),
  favoriteMovies: zod.string().nullable(),
  favoriteBooks: zod.string().nullable(),
  favoriteGames: zod.string().nullable(),
  interests: zod.array(zod.string()),
});

/**
 * @summary En annan användares profil – ålder i stället för födelsedatum
 */
export const GetUserProfileParams = zod.object({
  username: zod.string(),
});

export const GetUserProfileResponse = zod.object({
  username: zod.string(),
  displayUsername: zod.string(),
  firstName: zod.string().nullable(),
  avatar: zod.string().nullable(),
  city: zod.string().nullable(),
  county: zod.string().nullable(),
  bio: zod.string().nullable(),
  favoriteMusic: zod.string().nullable(),
  favoriteMovies: zod.string().nullable(),
  favoriteBooks: zod.string().nullable(),
  favoriteGames: zod.string().nullable(),
  interests: zod.array(zod.string()),
  age: zod.int(),
  createdAt: zod.iso.datetime({ offset: true }),
});
