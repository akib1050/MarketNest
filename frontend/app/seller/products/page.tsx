"use client";

import { SellerArea } from "@/components/areas";
import Link from "next/link";
import { useState } from "react";
import { buttonClass, Empty, ErrorNote, Loading, PageTitle, ProductImage, StatusBadge } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { money } from "@/lib/format";
import type { SellerProduct } from "@/lib/types";

function SellerProductsContent() {
  const { data: products, error: loadError, loading, reload } = useApi<SellerProduct[]>("/seller/products");
  const [error, setError] = useState("");

  const archive = async (product: SellerProduct) => {
    if (!window.confirm(`Remove "${product.name}" from your store? Past orders are kept.`)) return;
    setError("");
    try {
      await api(`/seller/products/${product.id}`, { method: "DELETE" });
      reload();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <>
      <PageTitle action={<Link href="/seller/products/new" className={buttonClass()}>Add product</Link>}>
        Products
      </PageTitle>
      <ErrorNote>{error || loadError}</ErrorNote>
      {loading && <Loading />}
      {products?.length === 0 && <Empty>You have not listed anything yet.</Empty>}
      {products && products.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-200 text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">Product</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3 text-right">Price</th>
                <th className="px-4 py-3 text-right">Stock</th>
                <th className="px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {products.map((p) => {
                const prices = p.variants.map((v) => v.price);
                const [low, high] = [Math.min(...prices), Math.max(...prices)];
                return (
                  <tr key={p.id}>
                    <td className="px-4 py-3">
                      <div className="flex items-center gap-3">
                        <ProductImage src={p.images[0] ?? null} alt="" className="h-10 w-10 shrink-0 rounded-md" />
                        <div>
                          <p className="font-medium">{p.name}</p>
                          <p className="text-slate-500">{p.categoryName} · {p.variants.length} variant(s)</p>
                        </div>
                      </div>
                    </td>
                    <td className="px-4 py-3"><StatusBadge status={p.status} /></td>
                    <td className="px-4 py-3 text-right tabular-nums">
                      {low === high ? money(low) : `${money(low)} – ${money(high)}`}
                    </td>
                    <td className={`px-4 py-3 text-right tabular-nums ${p.totalStock === 0 ? "text-red-700" : ""}`}>
                      {p.totalStock}
                    </td>
                    <td className="space-x-3 whitespace-nowrap px-4 py-3 text-right">
                      <Link href={`/seller/products/${p.id}`} className="font-medium text-brand-700 hover:underline">Edit</Link>
                      <button onClick={() => archive(p)} className="text-slate-500 hover:text-red-700">Remove</button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

export default function SellerProductsPage() {
  return (
    <SellerArea>
      <SellerProductsContent />
    </SellerArea>
  );
}
