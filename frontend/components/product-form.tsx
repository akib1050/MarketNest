"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { api, useApi } from "@/lib/api";
import type { Category, ProductStatus, SellerProduct } from "@/lib/types";
import { Button, Card, ErrorNote, Field, inputClass } from "./ui";

type VariantRow = { key: string; id: string | null; sku: string; name: string; price: string; stock: string };

const newRow = (): VariantRow => ({ key: crypto.randomUUID(), id: null, sku: "", name: "", price: "", stock: "0" });

function flatten(categories: Category[], prefix = ""): { id: string; label: string }[] {
  return categories.flatMap((c) => [
    { id: c.id, label: prefix + c.name },
    ...flatten(c.children, `${prefix}${c.name} › `),
  ]);
}

/** Create form when `product` is omitted, edit form otherwise. */
export function ProductForm({ product }: { product?: SellerProduct }) {
  const router = useRouter();
  const { data: categories } = useApi<Category[]>("/categories");
  const [variants, setVariants] = useState<VariantRow[]>(
    product
      ? product.variants.map((v) => ({
          key: v.id, id: v.id, sku: v.sku, name: v.name, price: String(v.price), stock: String(v.stock),
        }))
      : [newRow()],
  );
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const setVariant = (key: string, field: keyof VariantRow, value: string) =>
    setVariants((rows) => rows.map((r) => (r.key === key ? { ...r, [field]: value } : r)));

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const body = {
      name: form.get("name"),
      description: form.get("description"),
      brand: form.get("brand") || null,
      categoryId: form.get("categoryId"),
      status: form.get("status") as ProductStatus,
      imageUrls: String(form.get("imageUrls") ?? "").split("\n").map((u) => u.trim()).filter(Boolean),
      variants: variants.map((v) => ({
        id: v.id, sku: v.sku, name: v.name, price: Number(v.price), stock: Number(v.stock),
      })),
    };
    setBusy(true);
    setError("");
    try {
      await (product
        ? api(`/seller/products/${product.id}`, { method: "PUT", body })
        : api("/seller/products", { body }));
      router.push("/seller/products");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <form onSubmit={submit} className="space-y-6">
      <Card className="space-y-4">
        <Field label="Name" name="name" defaultValue={product?.name} required maxLength={200} />
        <label className="block text-sm">
          <span className="mb-1 block font-medium text-slate-700">Description</span>
          <textarea name="description" rows={5} defaultValue={product?.description} required maxLength={8000} className={inputClass} />
        </label>
        <div className="grid gap-4 sm:grid-cols-3">
          <Field label="Brand (optional)" name="brand" defaultValue={product?.brand ?? ""} maxLength={100} />
          <label className="block text-sm">
            <span className="mb-1 block font-medium text-slate-700">Category</span>
            {/* Keyed so the saved category is selected once the options arrive. */}
            <select key={categories ? "loaded" : "loading"} name="categoryId" defaultValue={product?.categoryId ?? ""} required className={inputClass}>
              <option value="" disabled>Choose…</option>
              {flatten(categories ?? []).map((c) => (
                <option key={c.id} value={c.id}>{c.label}</option>
              ))}
            </select>
          </label>
          <label className="block text-sm">
            <span className="mb-1 block font-medium text-slate-700">Status</span>
            <select name="status" defaultValue={product?.status ?? "Active"} className={inputClass}>
              <option value="Active">Active (visible to shoppers)</option>
              <option value="Draft">Draft (hidden)</option>
            </select>
          </label>
        </div>
        <label className="block text-sm">
          <span className="mb-1 block font-medium text-slate-700">Image URLs, one per line</span>
          <textarea
            name="imageUrls"
            rows={3}
            defaultValue={product?.images.join("\n")}
            placeholder="https://…"
            className={inputClass}
          />
        </label>
      </Card>

      <Card>
        <h2 className="font-semibold">Variants</h2>
        <p className="mb-4 text-sm text-slate-500">
          Each variant is one thing a shopper can buy, such as a size or colour. A product needs at least one.
        </p>
        <div className="space-y-3">
          {variants.map((v) => (
            <div key={v.key} className="grid grid-cols-2 items-end gap-3 sm:grid-cols-[1fr_1fr_110px_90px_auto]">
              <Field label="Option name" value={v.name} onChange={(e) => setVariant(v.key, "name", e.target.value)} placeholder="M / Blue" required maxLength={100} />
              <Field label="SKU" value={v.sku} onChange={(e) => setVariant(v.key, "sku", e.target.value)} required maxLength={64} />
              <Field label="Price ($)" type="number" min="0.01" step="0.01" value={v.price} onChange={(e) => setVariant(v.key, "price", e.target.value)} required />
              <Field label="Stock" type="number" min="0" step="1" value={v.stock} onChange={(e) => setVariant(v.key, "stock", e.target.value)} required />
              <Button
                type="button"
                variant="secondary"
                small
                disabled={variants.length === 1}
                onClick={() => setVariants((rows) => rows.filter((r) => r.key !== v.key))}
                className="mb-0.5"
              >
                Remove
              </Button>
            </div>
          ))}
        </div>
        <Button type="button" variant="secondary" small className="mt-4" onClick={() => setVariants((rows) => [...rows, newRow()])}>
          Add variant
        </Button>
      </Card>

      <ErrorNote>{error}</ErrorNote>
      <div className="flex items-center gap-4">
        <Button type="submit" disabled={busy}>{busy ? "Saving…" : product ? "Save changes" : "Create product"}</Button>
        <Link href="/seller/products" className="text-sm text-slate-500 hover:text-slate-900">Cancel</Link>
      </div>
    </form>
  );
}
