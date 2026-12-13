import type { z } from "zod";

import type { CreateTokenResponse } from "./generated/endpoints";
import type { LoginInput } from "./forms";
import { ApiError, createRequest, type Request, type RequestOptions } from "./http";

type Tokens = z.infer<typeof CreateTokenResponse>;

/** Säker lagring för refresh-tokenet (mobilen: expo-secure-store, aldrig AsyncStorage). */
export interface TokenStorage {
  get(): Promise<string | null>;
  set(refreshToken: string): Promise<void>;
  remove(): Promise<void>;
}

export interface TokenSession {
  signIn(input: LoginInput): Promise<void>;
  signOut(): Promise<void>;
  /** Anropar backenden med Authorization-header och förnyar tokenet när det behövs. */
  request: Request;
}

/** Förnya lite i förväg, så att tokenet inte hinner gå ut på vägen till servern. */
const MARGIN_MS = 30_000;

/**
 * Inloggning med token, för appar som inte har en webbläsares cookies. Access-tokenet (15 min)
 * finns bara i minnet; refresh-tokenet (14 dagar) sparas i `storage`.
 *
 * @param onSignedOut anropas när servern inte längre godtar inloggningen.
 */
export function createTokenSession(
  baseUrl: string,
  storage: TokenStorage,
  onSignedOut: () => void = () => {},
): TokenSession {
  const send = createRequest(baseUrl, "omit");

  let access: { token: string; expiresAt: number } | null = null;
  let refreshing: Promise<string | null> | null = null;
  // Räknas upp vid in- och utloggning. Ett svar som hör till en tidigare inloggning
  // kastas, annars kunde en pågående förnyelse logga in igen efter "Logga ut".
  let generation = 0;

  async function save(tokens: Tokens) {
    access = {
      token: tokens.accessToken,
      expiresAt: Date.now() + Number(tokens.expiresIn) * 1000,
    };
    await storage.set(tokens.refreshToken);
  }

  async function refresh(): Promise<string | null> {
    const current = generation;
    const refreshToken = await storage.get();
    if (!refreshToken) return null;
    try {
      const tokens = await send<Tokens>("/auth/token/refresh", {
        method: "POST",
        body: { refreshToken },
      });
      if (current !== generation) return null;
      await save(tokens);
      // Utloggad medan tokenet sparades: ta bort det igen.
      if (current !== generation) {
        access = null;
        await storage.remove();
        return null;
      }
      return tokens.accessToken;
    } catch (error) {
      // Bara ett tydligt nej från servern loggar ut – inte ett tappat nätverk.
      if (!(error instanceof ApiError && error.status === 401)) throw error;
      if (current === generation) {
        await signOut();
        onSignedOut();
      }
      return null;
    }
  }

  /** Flera anrop samtidigt delar på en enda förnyelse. */
  function refreshOnce() {
    refreshing ??= refresh().finally(() => {
      refreshing = null;
    });
    return refreshing;
  }

  async function signOut() {
    generation++;
    access = null;
    await storage.remove();
  }

  return {
    async signIn(input) {
      const tokens = await send<Tokens>("/auth/token", { method: "POST", body: input });
      generation++;
      await save(tokens);
    },

    signOut,

    async request<T>(path: string, options: RequestOptions = {}) {
      const call = (token: string | null) =>
        send<T>(path, {
          ...options,
          headers: { ...options.headers, ...(token ? { Authorization: `Bearer ${token}` } : {}) },
        });

      const valid = access && access.expiresAt - MARGIN_MS > Date.now();
      const token = valid ? access!.token : await refreshOnce();
      try {
        return await call(token);
      } catch (error) {
        // Servern nekade ett token vi trodde var giltigt (t.ex. fel klocka): förnya en gång.
        if (!token || !(error instanceof ApiError && error.status === 401)) throw error;
        const renewed = await refreshOnce();
        if (!renewed) throw error;
        return call(renewed);
      }
    },
  };
}
