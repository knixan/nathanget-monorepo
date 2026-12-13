import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { ApiError } from "./http";
import { createTokenSession } from "./token-session";

const login = { identifier: "kalle", password: "hemligt123" };

/** En låtsasserver: känner bara igen det senaste refresh-tokenet och räknar anrop. */
function skapaServer() {
  const server = {
    number: 0,
    refreshCalls: 0,
    valid: true,
    offline: false,
    hold: null as Promise<void> | null,
    seen: [] as (string | undefined)[],
  };
  const json = (status: number, body: unknown) =>
    new Response(body === null ? null : JSON.stringify(body), { status });
  const tokens = () => {
    server.number++;
    return json(200, {
      accessToken: `access-${server.number}`,
      refreshToken: `refresh-${server.number}`,
      expiresIn: 900,
    });
  };

  vi.stubGlobal("fetch", async (url: string, init: RequestInit) => {
    if (server.offline) throw new TypeError("Network request failed");
    const path = new URL(url).pathname;
    if (path === "/auth/token") return tokens();
    if (path === "/auth/token/refresh") {
      server.refreshCalls++;
      await server.hold;
      return server.valid ? tokens() : json(401, { error: "Inte inloggad" });
    }
    const authorization = (init.headers as Record<string, string>).Authorization;
    server.seen.push(authorization);
    return authorization === `Bearer access-${server.number}`
      ? json(200, { ok: true })
      : json(401, { error: "Inte inloggad" });
  });
  return server;
}

function skapaLagring(value: string | null = null) {
  const storage = {
    value,
    get: async () => storage.value,
    set: async (v: string) => void (storage.value = v),
    remove: async () => void (storage.value = null),
  };
  return storage;
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
});
afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

describe("createTokenSession", () => {
  it("loggar in, skickar Authorization och sparar bara refresh-tokenet", async () => {
    const server = skapaServer();
    const storage = skapaLagring();
    const session = createTokenSession("http://api.test", storage);

    await session.signIn(login);
    await session.request("/me/profile");

    expect(server.seen).toEqual(["Bearer access-1"]);
    expect(storage.value).toBe("refresh-1");
    expect(server.refreshCalls).toBe(0);
  });

  it("fortsätter inloggad efter omstart av appen", async () => {
    skapaServer();
    const session = createTokenSession("http://api.test", skapaLagring("refresh-0"));

    await expect(session.request("/me/profile")).resolves.toEqual({ ok: true });
  });

  it("förnyar när tokenet gått ut, men bara en gång för samtidiga anrop", async () => {
    const server = skapaServer();
    const storage = skapaLagring();
    const session = createTokenSession("http://api.test", storage);
    await session.signIn(login);

    vi.advanceTimersByTime(15 * 60_000);
    await Promise.all([session.request("/a"), session.request("/b"), session.request("/c")]);

    expect(server.refreshCalls).toBe(1);
    expect(storage.value).toBe("refresh-2");
  });

  it("förnyar och försöker igen om servern nekar ett token som såg giltigt ut", async () => {
    const server = skapaServer();
    const session = createTokenSession("http://api.test", skapaLagring());
    await session.signIn(login);
    server.number = 5; // servern godtar inte längre access-1

    await expect(session.request("/me/profile")).resolves.toEqual({ ok: true });
    expect(server.refreshCalls).toBe(1);
  });

  it("loggar ut när refresh-tokenet inte gäller längre", async () => {
    const server = skapaServer();
    server.valid = false;
    const storage = skapaLagring("refresh-0");
    const onSignedOut = vi.fn();
    const session = createTokenSession("http://api.test", storage, onSignedOut);

    await expect(session.request("/me/profile")).rejects.toEqual(
      new ApiError(401, "Inte inloggad"),
    );
    expect(storage.value).toBeNull();
    expect(onSignedOut).toHaveBeenCalledOnce();
  });

  it("loggar inte ut för att nätverket är borta", async () => {
    const server = skapaServer();
    server.offline = true;
    const storage = skapaLagring("refresh-0");
    const session = createTokenSession("http://api.test", storage);

    await expect(session.request("/me/profile")).rejects.toThrow("Network request failed");
    expect(storage.value).toBe("refresh-0");
  });

  it("en förnyelse som pågår när man loggar ut loggar inte in igen", async () => {
    const server = skapaServer();
    let release = () => {};
    server.hold = new Promise((resolve) => (release = resolve));
    const storage = skapaLagring("refresh-0");
    const session = createTokenSession("http://api.test", storage);

    const pending = session.request("/me/profile");
    await vi.waitFor(() => expect(server.refreshCalls).toBe(1));
    await session.signOut();
    release();

    await expect(pending).rejects.toThrow("Inte inloggad");
    expect(storage.value).toBeNull();
  });
});
