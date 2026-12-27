"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useSession } from "@/components/session";
import { Button, ErrorNote } from "@/components/ui";
import { api } from "@/lib/api";
import { money } from "@/lib/format";
import type { Cart, ProductDetail } from "@/lib/types";

export function BuyBox({ product }: { product: ProductDetail }) {
  const { user, setCartCount } = useSession();
  const router = useRouter();
  const [variantId, setVariantId] = useState((product.variants.find((v) => v.stock > 0) ?? product.variants[0])?.id);
  const [quantity, setQuantity] = useState(1);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [added, setAdded] = useState(false);

  const variant = product.variants.find((v) => v.id === variantId);
  if (!variant) return <p className="mt-6 text-sm text-slate-500">This product is not available right now.</p>;

  const addToCart = async () => {
    if (!user) {
      router.push(`/login?next=${encodeURIComponent(`/products/${product.slug}`)}`);
      return;
    }
    setBusy(true);
    setError("");
    setAdded(false);
    try {
      const cart = await api<Cart>("/cart/items", { body: { variantId: variant.id, quantity } });
      setCartCount(cart.itemCount);
      setAdded(true);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="mt-6 space-y-4 rounded-xl border border-slate-200 bg-white p-5">
      <p className="text-3xl font-semibold tabular-nums">{money(variant.price)}</p>

      {product.variants.length > 1 && (
        <fieldset>
          <legend className="mb-2 text-sm font-medium text-slate-700">Option</legend>
          <div className="flex flex-wrap gap-2">
            {product.variants.map((v) => (
              <button
                key={v.id}
                type="button"
                onClick={() => {
                  setVariantId(v.id);
                  setQuantity(1);
                  setAdded(false);
                }}
                aria-pressed={v.id === variant.id}
                className={`rounded-lg border px-3 py-1.5 text-sm ${
                  v.id === variant.id ? "border-brand-600 bg-brand-50 text-brand-700" : "border-slate-300 hover:bg-slate-50"
                } ${v.stock === 0 ? "text-slate-400 line-through" : ""}`}
              >
                {v.name}
              </button>
            ))}
          </div>
        </fieldset>
      )}

      {variant.stock === 0 ? (
        <p className="text-sm font-medium text-red-700">Out of stock</p>
      ) : (
        <>
          <p className="text-sm text-slate-600">
            {variant.stock <= 5 ? `Only ${variant.stock} left` : "In stock"}
          </p>
          <div className="flex items-center gap-3">
            <label className="text-sm">
              <span className="sr-only">Quantity</span>
              <select
                value={quantity}
                onChange={(e) => setQuantity(Number(e.target.value))}
                className="rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-sm"
              >
                {Array.from({ length: Math.min(variant.stock, 10) }, (_, i) => i + 1).map((n) => (
                  <option key={n} value={n}>{n}</option>
                ))}
              </select>
            </label>
            <Button onClick={addToCart} disabled={busy} className="flex-1">
              {busy ? "Adding…" : "Add to cart"}
            </Button>
          </div>
        </>
      )}

      <ErrorNote>{error}</ErrorNote>
      {added && (
        <p className="text-sm text-brand-700">
          Added to your cart. <Link href="/cart" className="font-medium underline">View cart</Link>
        </p>
      )}
    </div>
  );
}
