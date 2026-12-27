"use client";

import { useState, type FormEvent, type ReactNode } from "react";
import { api, useApi } from "@/lib/api";
import type { SellerProfile } from "@/lib/types";
import { SectionNav } from "./section-nav";
import { RequireAuth } from "./session";
import { Button, Card, ErrorNote, Field, inputClass, Loading } from "./ui";

// These guards wrap each page's content rather than living in a layout: a layout that withholds
// {children} hides the page from Next.js's prerender, so the guard belongs inside the page.

/** Shows the seller area only to approved sellers; everyone else sees where their application stands. */
function SellerGate({ children }: { children: ReactNode }) {
  // The API answers 204 (undefined here) when the user has never applied.
  const { data: profile, error, loading, setData } = useApi<SellerProfile | undefined>("/seller/profile");
  const [formError, setFormError] = useState("");
  const [busy, setBusy] = useState(false);

  if (loading) return <Loading />;
  if (error) return <ErrorNote>{error}</ErrorNote>;

  if (!profile) {
    const apply = async (event: FormEvent<HTMLFormElement>) => {
      event.preventDefault();
      const form = new FormData(event.currentTarget);
      setBusy(true);
      setFormError("");
      try {
        setData(
          await api<SellerProfile>("/seller/apply", {
            body: { storeName: form.get("storeName"), description: form.get("description") || null },
          }),
        );
      } catch (e) {
        setFormError((e as Error).message);
      } finally {
        setBusy(false);
      }
    };

    return (
      <Card className="mx-auto max-w-lg">
        <h1 className="text-xl font-semibold">Start selling on MarketNest</h1>
        <p className="mt-1 text-sm text-slate-600">
          Tell us about your store. An administrator reviews every application before you can list products.
        </p>
        <form onSubmit={apply} className="mt-5 space-y-4">
          <Field label="Store name" name="storeName" required minLength={3} maxLength={80} />
          <label className="block text-sm">
            <span className="mb-1 block font-medium text-slate-700">What will you sell? (optional)</span>
            <textarea name="description" rows={3} maxLength={1000} className={inputClass} />
          </label>
          <ErrorNote>{formError}</ErrorNote>
          <Button type="submit" disabled={busy}>{busy ? "Submitting…" : "Apply"}</Button>
        </form>
      </Card>
    );
  }

  if (profile.status !== "Approved") {
    const messages = {
      Pending: "Your application is being reviewed. You will be able to list products once it is approved.",
      Rejected: "Your application was not approved. Contact support if you think this is a mistake.",
      Suspended: "Your seller account is suspended. Contact support for details.",
    };
    return (
      <Card className="mx-auto max-w-lg">
        <h1 className="text-xl font-semibold">{profile.storeName}</h1>
        <p className="mt-2 text-sm text-slate-600">{messages[profile.status]}</p>
      </Card>
    );
  }

  return (
    <>
      <p className="mb-2 text-sm text-slate-500">Seller dashboard · {profile.storeName}</p>
      <SectionNav
        links={[
          ["/seller", "Overview"],
          ["/seller/products", "Products"],
          ["/seller/orders", "Orders"],
        ]}
      />
      {children}
    </>
  );
}

export function SellerArea({ children }: { children: ReactNode }) {
  return (
    <RequireAuth>
      <SellerGate>{children}</SellerGate>
    </RequireAuth>
  );
}

export function AdminArea({ children }: { children: ReactNode }) {
  return (
    <RequireAuth role="Admin">
      <p className="mb-2 text-sm text-slate-500">Admin panel</p>
      <SectionNav
        links={[
          ["/admin", "Overview"],
          ["/admin/sellers", "Sellers"],
          ["/admin/users", "Users"],
          ["/admin/orders", "Orders"],
          ["/admin/categories", "Categories"],
        ]}
      />
      {children}
    </RequireAuth>
  );
}
