import "server-only";

const apiUrl = (process.env.API_URL?.trim() || "http://localhost:5030").replace(/\/+$/, "");

/** Fetches public catalogue data during server rendering. Returns null on 404. */
export async function serverApi<T>(path: string): Promise<T | null> {
  const res = await fetch(`${apiUrl}/api${path}`);
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`API ${path} failed with ${res.status}`);
  return (await res.json()) as T;
}
