import {
  ApiError,
  createTokenSession,
  toRegisterRequest,
  type LoginInput,
  type RegisterInput,
  type SessionUser,
} from "@nathanget/api-client";
import { queryOptions, useQuery } from "@tanstack/react-query";
import * as SecureStore from "expo-secure-store";

import { API_URL } from "@/lib/config";
import { queryClient } from "@/lib/query-client";

// Mobilen har ingen webbläsare som sköter cookies, så den loggar in med token. Bara
// refresh-tokenet sparas, i Keychain (iOS) respektive krypterat med Keystore (Android).
// THIS_DEVICE_ONLY: följer inte med i en säkerhetskopia till en annan telefon.
const KEY = "nathanget.refresh-token";
const options = { keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY };

const session = createTokenSession(
  API_URL,
  {
    get: () => SecureStore.getItemAsync(KEY, options),
    set: (token) => SecureStore.setItemAsync(KEY, token, options),
    remove: () => SecureStore.deleteItemAsync(KEY, options),
  },
  () => setUser(null),
);

/** Anropar backenden som den inloggade användaren. Använd den för alla API-anrop. */
export const request = session.request;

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
  await session.signIn(input);
  removeUserData();
  return queryClient.fetchQuery({ ...sessionQuery, staleTime: 0 });
}

export async function signOut() {
  await session.signOut();
  setUser(null);
}

/** Registrerar. Kontot skapas när länken i mejlet öppnas i webbläsaren, sedan loggar man in här. */
export async function signUp(input: RegisterInput) {
  await request("/auth/register", { method: "POST", body: toRegisterRequest(input) });
}

/** Samma svar oavsett om adressen har ett konto. Max ett mejl per minut och adress. */
export async function resendVerification(email: string) {
  await request("/auth/resend-verification", { method: "POST", body: { email } });
}

/**
 * Tömmer allt annat i cachen, så att nästa användare på samma telefon inte ser den förras data.
 * Inte queryClient.clear(): då märker komponenter som redan visar useSession() ingenting.
 */
function removeUserData() {
  queryClient.removeQueries({ predicate: (q) => q.queryKey[0] !== sessionQuery.queryKey[0] });
}

function setUser(user: SessionUser | null) {
  removeUserData();
  queryClient.setQueryData(sessionQuery.queryKey, user);
}
