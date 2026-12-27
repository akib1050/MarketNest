"use client";

import Link from "next/link";
import { useState } from "react";
import { RequireAuth, useSession } from "@/components/session";
import { buttonClass, Card, Empty, ErrorNote, Loading, PageTitle, ProductImage } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { money } from "@/lib/format";
import type { Cart } from "@/lib/types";

function CartContents() {
  const { setCartCount } = useSession();
  const { data: cart, error: loadError, loading, setData } = useApi<Cart>("/cart");
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState<string | null>(null);

  const change = async (itemId: string, quantity: number | null) => {
    setBusyId(itemId);
    setError("");
    try {
      const updated =
        quantity === null
          ? await api<Cart>(`/cart/items/${itemId}`, { method: "DELETE" })
          : await api<Cart>(`/cart/items/${itemId}`, { method: "PUT", body: { quantity } });
      setData(updated);
      setCartCount(updated.itemCount);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusyId(null);
    }
  };

  if (loading) return <Loading />;
  if (!cart) return <ErrorNote>{loadError}</ErrorNote>;
  if (cart.items.length === 0) {
    return (
      <Empty>
        Your cart is empty. <Link href="/products" className="font-medium text-brand-700 underline">Browse products</Link>
      </Empty>
    );
  }

  const canCheckout = cart.items.every((i) => i.available);

  return (
    <div className="grid gap-6 lg:grid-cols-[1fr_320px]">
      <div className="space-y-3">
        <ErrorNote>{error}</ErrorNote>
        {cart.items.map((item) => (
          <Card key={item.id} className="flex gap-4">
            <ProductImage src={item.imageUrl} alt="" className="h-24 w-24 shrink-0 rounded-lg" />
            <div className="min-w-0 flex-1">
              <Link href={`/products/${item.productSlug}`} className="font-medium hover:text-brand-700">
                {item.productName}
              </Link>
              <p className="text-sm text-slate-500">
                {item.variantName} · {item.storeName}
              </p>
              {!item.available && (
                <p className="mt-1 text-sm text-red-700">
                  {item.stock === 0 ? "No longer available. Remove it to check out." : `Only ${item.stock} left. Reduce the quantity.`}
                </p>
              )}
              <div className="mt-3 flex items-center gap-3 text-sm">
                <select
                  aria-label={`Quantity of ${item.productName}`}
                  value={item.quantity}
                  disabled={busyId === item.id}
                  onChange={(e) => change(item.id, Number(e.target.value))}
                  className="rounded-lg border border-slate-300 bg-white px-2 py-1"
                >
                  {Array.from({ length: Math.max(item.quantity, Math.min(item.stock, 10)) }, (_, i) => i + 1).map((n) => (
                    <option key={n} value={n}>{n}</option>
                  ))}
                </select>
                <button
                  onClick={() => change(item.id, null)}
                  disabled={busyId === item.id}
                  className="text-slate-500 hover:text-red-700"
                >
                  Remove
                </button>
              </div>
            </div>
            <p className="font-semibold tabular-nums">{money(item.lineTotal)}</p>
          </Card>
        ))}
      </div>

      <Card className="h-fit space-y-4">
        <div className="flex justify-between text-sm">
          <span>Subtotal ({cart.itemCount} {cart.itemCount === 1 ? "item" : "items"})</span>
          <span className="font-semibold tabular-nums">{money(cart.subtotal)}</span>
        </div>
        <div className="flex justify-between text-sm text-slate-600">
          <span>Shipping</span>
          <span>Free</span>
        </div>
        {canCheckout ? (
          <Link href="/checkout" className={`${buttonClass()} w-full`}>Proceed to checkout</Link>
        ) : (
          <p className="text-sm text-red-700">Fix the items marked above to continue.</p>
        )}
      </Card>
    </div>
  );
}

export default function CartPage() {
  return (
    <>
      <PageTitle>Your cart</PageTitle>
      <RequireAuth>
        <CartContents />
      </RequireAuth>
    </>
  );
}
