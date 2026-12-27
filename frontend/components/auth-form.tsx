"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useState, type FormEvent } from "react";
import { useSession } from "./session";
import { Button, Card, ErrorNote, Field } from "./ui";

export function AuthForm({ mode }: { mode: "login" | "register" }) {
  const { signIn, register } = useSession();
  const router = useRouter();
  const nextParam = useSearchParams().get("next");
  // Only follow same-site paths, so a crafted link cannot bounce the user to another origin.
  const next = nextParam?.startsWith("/") && !nextParam.startsWith("//") ? nextParam : "/";
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const isLogin = mode === "login";

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const [fullName, email, password] = ["fullName", "email", "password"].map((k) => String(form.get(k) ?? ""));
    setBusy(true);
    setError("");
    try {
      await (isLogin ? signIn(email, password) : register(fullName, email, password));
      router.replace(next);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      // Reset even on success: the router keeps this page alive in the background after navigating away.
      setBusy(false);
    }
  };

  const otherHref = `${isLogin ? "/register" : "/login"}${nextParam ? `?next=${encodeURIComponent(nextParam)}` : ""}`;

  return (
    <div className="mx-auto max-w-sm">
      <Card>
        <h1 className="mb-5 text-xl font-semibold">{isLogin ? "Sign in" : "Create your account"}</h1>
        <form onSubmit={submit} className="space-y-4">
          {!isLogin && <Field label="Full name" name="fullName" autoComplete="name" required maxLength={100} />}
          <Field label="Email" name="email" type="email" autoComplete="email" required />
          <Field
            label="Password"
            name="password"
            type="password"
            autoComplete={isLogin ? "current-password" : "new-password"}
            required
            minLength={isLogin ? undefined : 8}
          />
          {!isLogin && (
            <p className="text-xs text-slate-500">At least 8 characters, with upper and lower case letters and a digit.</p>
          )}
          <ErrorNote>{error}</ErrorNote>
          <Button type="submit" disabled={busy} className="w-full">
            {busy ? "Please wait…" : isLogin ? "Sign in" : "Create account"}
          </Button>
        </form>
        <p className="mt-4 text-center text-sm text-slate-600">
          {isLogin ? "New here? " : "Already have an account? "}
          <Link href={otherHref} className="font-medium text-brand-700 hover:underline">
            {isLogin ? "Create an account" : "Sign in"}
          </Link>
        </p>
      </Card>

      {isLogin && (
        <p className="mt-4 text-center text-xs text-slate-500">
          Demo accounts: customer@, seller@ or admin@marketnest.dev, password <code>Passw0rd!</code>
        </p>
      )}
    </div>
  );
}
