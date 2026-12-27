"use client";

import { useEffect, useState } from "react";
import type { AuthResponse, User } from "./types";

export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
  }
}

// The access token lives only in memory. A page reload gets a new one from the HttpOnly refresh cookie.
let accessToken: string | null = null;
let refreshing: Promise<User | null> | null = null;
const sessionListeners = new Set<(user: User | null) => void>();

export function onSessionChange(listener: (user: User | null) => void) {
  sessionListeners.add(listener);
  return () => void sessionListeners.delete(listener);
}

export function setSession(auth: AuthResponse | null) {
  accessToken = auth?.accessToken ?? null;
  sessionListeners.forEach((listener) => listener(auth?.user ?? null));
}

/**
 * Trades the refresh cookie for a new access token. Concurrent callers share one request:
 * refresh tokens are single-use, and the API treats a replay as theft and ends every session.
 */
export function refreshSession(): Promise<User | null> {
  refreshing ??= (async () => {
    try {
      const res = await fetch("/api/auth/refresh", { method: "POST" });
      const auth = res.ok ? ((await res.json()) as AuthResponse) : null;
      setSession(auth);
      return auth?.user ?? null;
    } catch {
      return null;
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

async function errorMessage(res: Response): Promise<string> {
  try {
    const problem = await res.json();
    if (problem.errors) return Object.values(problem.errors as Record<string, string[]>).flat().join(" ");
    return problem.detail ?? problem.title ?? res.statusText;
  } catch {
    return res.status === 429 ? "Too many attempts. Wait a minute and try again." : res.statusText || "Request failed";
  }
}

export async function api<T>(path: string, options: { method?: string; body?: unknown } = {}): Promise<T> {
  const send = () =>
    fetch(`/api${path}`, {
      method: options.method ?? (options.body === undefined ? "GET" : "POST"),
      headers: {
        ...(options.body === undefined ? {} : { "Content-Type": "application/json" }),
        ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      },
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
    });

  let res = await send();
  if (res.status === 401 && !path.startsWith("/auth/")) {
    if (await refreshSession()) res = await send();
  }
  if (!res.ok) throw new ApiError(res.status, await errorMessage(res));
  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

/** Loads a resource on mount and whenever the path changes. Pass null to skip. */
export function useApi<T>(path: string | null) {
  const [state, setState] = useState<{ data?: T; error?: string; loading: boolean }>({ loading: path !== null });
  const [version, setVersion] = useState(0);

  useEffect(() => {
    if (path === null) return;
    let cancelled = false;
    api<T>(path).then(
      (data) => !cancelled && setState({ data, loading: false }),
      (e: Error) => !cancelled && setState({ error: e.message, loading: false }),
    );
    return () => {
      cancelled = true;
    };
  }, [path, version]);

  return {
    ...state,
    reload: () => setVersion((v) => v + 1),
    setData: (data: T) => setState({ data, loading: false }),
  };
}
