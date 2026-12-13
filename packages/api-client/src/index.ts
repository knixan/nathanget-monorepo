import type { z } from "zod";

import type {
  GetMyProfileResponse,
  GetSessionResponse,
  GetUserProfileResponse,
} from "./generated/endpoints";

export * from "./forms";
export * from "./http";
export * from "./token-session";

/** Den inloggade användaren. */
export type SessionUser = z.infer<typeof GetSessionResponse>;
/** Egen profil (redigerbar). */
export type Profile = z.infer<typeof GetMyProfileResponse>;
/** Annan användares profil – ingen e-post/exakt födelsedatum, bara ålder. */
export type PublicProfile = z.infer<typeof GetUserProfileResponse>;
/** Fält som visas på en profil (både egen och andras). */
export type ProfileFields = Omit<PublicProfile, "age" | "createdAt">;
