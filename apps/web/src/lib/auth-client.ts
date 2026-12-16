import { queryOptions, useQuery } from "@tanstack/react-query";

import { request } from "@/lib/api";
import { queryClient } from "@/lib/query-client";
import {
  ApiError,
  toRegisterRequest,
  type LoginInput,
  type RegisterInput,
  type SessionUser,
  type VerifyEmailInput,
} from "@nathanget/api-client";

// Inloggningen ligger i en HttpOnly-cookie som JavaScript inte kan läsa. Vem som är inloggad
// får vi därför fråga servern om – och det är alltid servern som avgör vad man får se.

/** Den inloggade användaren, eller `null` för utloggad. */
export const sessionQuery = queryOptions({
  queryKey: ["session"],
  queryFn: async (): Promise<SessionUser | null> => {
    try {
      return await request<SessionUser>("/auth/session");
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) return null;
      throw error;
    }
  },
  staleTime: 60_000,
  retry: false,
});

export function useSession() {
  return useQuery(sessionQuery);
}

export async function signIn(input: LoginInput) {
  const user = await request<SessionUser>("/auth/login", { method: "POST", body: input });
  startSession(user);
  return user;
}

export async function signOut() {
  await request("/auth/logout", { method: "POST" });
  startSession(null);
}

/** Registrerar. Kontot skapas först när e-postadressen är bekräftad (verifyEmail). */
export async function signUp(input: RegisterInput) {
  await request("/auth/register", { method: "POST", body: toRegisterRequest(input) });
}

/** Skapar kontot med länken och lösenordet från registreringen, och loggar in. */
export async function verifyEmail(input: VerifyEmailInput & { token: string }) {
  await request("/auth/verify-email", { method: "POST", body: input });
  removeUserData();
  return queryClient.fetchQuery({ ...sessionQuery, staleTime: 0 });
}

/** Samma svar oavsett om adressen har ett konto. Max ett mejl per minut och adress. */
export async function resendVerification(email: string) {
  await request("/auth/resend-verification", { method: "POST", body: { email } });
}

/** Samma svar oavsett om adressen har ett konto. Högst ett mejl per spärrtid och adress. */
export async function forgotPassword(email: string) {
  await request("/auth/forgot-password", { method: "POST", body: { email } });
}

/**
 * Väljer ett nytt lösenord med länken från mejlet. Alla inloggningar loggas ut, också den här
 * webbläsarens. Man loggar in igen med det nya lösenordet.
 */
export async function resetPassword(input: { token: string; password: string }) {
  await request("/auth/reset-password", { method: "POST", body: input });
  startSession(null);
}

/** Byter lösenord. Den här webbläsaren får en ny cookie, alla andra inloggningar loggas ut. */
export async function changePassword(input: { currentPassword: string; newPassword: string }) {
  await request("/auth/change-password", { method: "POST", body: input });
}

/**
 * Tömmer allt annat i cachen, så att nästa användare på samma dator inte ser den förras data.
 * Inte queryClient.clear(): då märker komponenter som redan visar useSession() ingenting.
 */
function removeUserData() {
  queryClient.removeQueries({ predicate: (q) => q.queryKey[0] !== sessionQuery.queryKey[0] });
}

function startSession(user: SessionUser | null) {
  removeUserData();
  queryClient.setQueryData(sessionQuery.queryKey, user);
}
