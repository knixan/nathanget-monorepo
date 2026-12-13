/** Ett felsvar från backenden. `message` är serverns text (`{ "error": "…" }`) och kan visas. */
export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

/** Text att visa för användaren. Tekniska fel (t.ex. inget nätverk) får en allmän text. */
export function errorMessage(error: unknown): string {
  return error instanceof ApiError ? error.message : "Något gick fel. Försök igen.";
}

export interface RequestOptions {
  method?: "GET" | "POST" | "PATCH" | "PUT" | "DELETE";
  /** Skickas som JSON. */
  body?: unknown;
  headers?: Record<string, string>;
}

export type Request = <T = void>(path: string, options?: RequestOptions) => Promise<T>;

/**
 * Anropar backenden och kastar {@link ApiError} vid fel. Används av både webben (cookie) och
 * mobilen (token, se token-session.ts).
 */
export function createRequest(
  baseUrl: string,
  credentials: RequestCredentials = "same-origin",
): Request {
  return async <T>(path: string, { method = "GET", body, headers }: RequestOptions = {}) => {
    const res = await fetch(`${baseUrl}${path}`, {
      method,
      credentials,
      headers: {
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
        ...headers,
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    if (!res.ok) {
      const error = (await res.json().catch(() => null)) as { error?: string } | null;
      throw new ApiError(res.status, error?.error ?? `Begäran misslyckades (${res.status})`);
    }
    // 204 No Content har ingen body att läsa.
    return (res.status === 204 ? undefined : await res.json()) as T;
  };
}
