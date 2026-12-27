import Link from "next/link";
import { ProductGrid } from "@/components/product-card";
import { Suspense } from "react";
import { buttonClass, Loading } from "@/components/ui";
import { serverApi } from "@/lib/server-api";
import type { Category, Paged, ProductListItem } from "@/lib/types";

async function Catalogue() {
  const [latest, categories] = await Promise.all([
    serverApi<Paged<ProductListItem>>("/products?pageSize=8&sort=newest"),
    serverApi<Category[]>("/categories"),
  ]);

  return (
    <>
      <section>
        <h2 className="mb-4 text-lg font-semibold">Shop by category</h2>
        <div className="flex flex-wrap gap-2">
          {(categories ?? []).map((c) => (
            <Link
              key={c.id}
              href={`/products?category=${c.slug}`}
              className="rounded-full border border-slate-300 bg-white px-4 py-1.5 text-sm hover:border-brand-600 hover:text-brand-700"
            >
              {c.name}
            </Link>
          ))}
        </div>
      </section>

      <section>
        <div className="mb-4 flex items-baseline justify-between">
          <h2 className="text-lg font-semibold">New arrivals</h2>
          <Link href="/products" className="text-sm font-medium text-brand-700 hover:underline">View all</Link>
        </div>
        <ProductGrid products={latest?.items ?? []} />
      </section>
    </>
  );
}

export default function HomePage() {
  return (
    <div className="space-y-12">
      <section className="rounded-2xl bg-brand-700 px-8 py-14 text-white">
        <h1 className="max-w-xl text-4xl font-bold tracking-tight">Independent sellers. One checkout.</h1>
        <p className="mt-3 max-w-xl text-brand-100">
          Browse electronics, fashion and home goods from stores you will not find anywhere else.
        </p>
        <div className="mt-6 flex gap-3">
          <Link href="/products" className={buttonClass("secondary")}>Shop all products</Link>
          <Link href="/seller" className="inline-flex items-center px-2 text-sm font-medium underline underline-offset-4">
            Start selling
          </Link>
        </div>
      </section>

      <Suspense fallback={<Loading />}>
        <Catalogue />
      </Suspense>
    </div>
  );
}
