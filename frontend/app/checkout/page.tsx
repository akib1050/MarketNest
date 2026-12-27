"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { RequireAuth, useSession } from "@/components/session";
import { Button, Card, Empty, ErrorNote, Field, Loading, PageTitle } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { money } from "@/lib/format";
import type { Cart, Order } from "@/lib/types";

function CheckoutForm() {
  const { user, setCartCount } = useSession();
  const router = useRouter();
  const { data: cart, error: loadError, loading } = useApi<Cart>("/cart");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  if (loading) return <Loading />;
  if (!cart) return <ErrorNote>{loadError}</ErrorNote>;
  if (cart.items.length === 0) {
    return (
      <Empty>
        There is nothing to check out. <Link href="/products" className="font-medium text-brand-700 underline">Browse products</Link>
      </Empty>
    );
  }

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = Object.fromEntries(new FormData(event.currentTarget)) as Record<string, string>;
    setBusy(true);
    setError("");
    try {
      const order = await api<Order>("/checkout", {
        body: { shippingAddress: { ...form, line2: form.line2 || null } },
      });
      setCartCount(0);
      router.replace(`/account/orders/${order.id}?placed=1`);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <form onSubmit={submit} className="grid gap-6 lg:grid-cols-[1fr_340px]">
      <Card className="space-y-4">
        <h2 className="font-semibold">Shipping address</h2>
        <Field label="Full name" name="fullName" defaultValue={user?.fullName} autoComplete="name" required maxLength={100} />
        <Field label="Address line 1" name="line1" autoComplete="address-line1" required maxLength={200} />
        <Field label="Address line 2 (optional)" name="line2" autoComplete="address-line2" maxLength={200} />
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="City" name="city" autoComplete="address-level2" required maxLength={100} />
          <Field label="Postal code" name="postalCode" autoComplete="postal-code" required maxLength={20} />
          <Field label="Country" name="country" autoComplete="country-name" required maxLength={100} />
          <Field label="Phone" name="phone" type="tel" autoComplete="tel" required maxLength={30} />
        </div>
        <div className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-900">
          Demo mode: payment is simulated. Placing the order will not charge you.
        </div>
      </Card>

      <Card className="h-fit space-y-4">
        <h2 className="font-semibold">Order summary</h2>
        <ul className="space-y-2 text-sm">
          {cart.items.map((item) => (
            <li key={item.id} className="flex justify-between gap-3">
              <span className="min-w-0">
                {item.productName} <span className="text-slate-500">({item.variantName}) × {item.quantity}</span>
              </span>
              <span className="tabular-nums">{money(item.lineTotal)}</span>
            </li>
          ))}
        </ul>
        <div className="flex justify-between border-t border-slate-200 pt-3 font-semibold">
          <span>Total</span>
          <span className="tabular-nums">{money(cart.subtotal)}</span>
        </div>
        <ErrorNote>{error}</ErrorNote>
        <Button type="submit" disabled={busy} className="w-full">
          {busy ? "Placing order…" : `Place order · ${money(cart.subtotal)}`}
        </Button>
        <Link href="/cart" className="block text-center text-sm text-slate-500 hover:text-slate-900">Back to cart</Link>
      </Card>
    </form>
  );
}

export default function CheckoutPage() {
  return (
    <>
      <PageTitle>Checkout</PageTitle>
      <RequireAuth>
        <CheckoutForm />
      </RequireAuth>
    </>
  );
}
