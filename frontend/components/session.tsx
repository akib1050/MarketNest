"use client";

import { useRouter } from "next/navigation";
import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from "react";
import { api, onSessionChange, refreshSession, setSession } from "@/lib/api";
import type { AuthResponse, Cart, User } from "@/lib/types";
import { Loading } from "./ui";

type Session = {
  /** False until the first refresh attempt finishes, so pages do not flash a signed-out state. */
  ready: boolean;
  user: User | null;
  cartCount: number;
  setCartCount: (count: number) => void;
  signIn: (email: string, password: string) => Promise<void>;
  register: (fullName: string, email: string, password: string) => Promise<void>;
  signOut: () => Promise<void>;
};

const SessionContext = createContext<Session | null>(null);

export function useSession() {
  const session = useContext(SessionContext);
  if (!session) throw new Error("useSession must be used inside SessionProvider");
  return session;
}

export function SessionProvider({ children }: { children: ReactNode }) {
  const [ready, setReady] = useState(false);
  const [user, setUser] = useState<User | null>(null);
  const [cartCount, setCartCount] = useState(0);

  useEffect(() => {
    const unsubscribe = onSessionChange(setUser);
    refreshSession().finally(() => setReady(true));
    return unsubscribe;
  }, []);

  const userId = user?.id;
  useEffect(() => {
    if (!userId) return;
    let cancelled = false;
    api<Cart>("/cart").then((cart) => !cancelled && setCartCount(cart.itemCount), () => {});
    return () => {
      cancelled = true;
    };
  }, [userId]);

  const signIn = useCallback(async (email: string, password: string) => {
    setSession(await api<AuthResponse>("/auth/login", { body: { email, password } }));
  }, []);

  const register = useCallback(async (fullName: string, email: string, password: string) => {
    setSession(await api<AuthResponse>("/auth/register", { body: { fullName, email, password } }));
  }, []);

  const signOut = useCallback(async () => {
    await api("/auth/logout", { method: "POST" }).catch(() => {});
    setSession(null);
    setCartCount(0);
  }, []);

  return (
    <SessionContext.Provider
      value={{ ready, user, cartCount: user ? cartCount : 0, setCartCount, signIn, register, signOut }}
    >
      {children}
    </SessionContext.Provider>
  );
}

/** Renders children only for a signed-in user (optionally with a role); otherwise sends them to sign in. */
export function RequireAuth({ role, children }: { role?: string; children: ReactNode }) {
  const { ready, user } = useSession();
  const router = useRouter();

  useEffect(() => {
    if (ready && !user) router.replace(`/login?next=${encodeURIComponent(window.location.pathname)}`);
  }, [ready, user, router]);

  if (!ready || !user) return <Loading />;
  if (role && !user.roles.includes(role)) {
    return <p className="py-12 text-center text-sm text-slate-600">You do not have access to this page.</p>;
  }
  return <>{children}</>;
}
