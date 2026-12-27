import Link from "next/link";
import { ProductGrid } from "@/components/product-card";
import { Suspense } from "react";
import { Button, Empty, inputClass, Loading } from "@/components/ui";
import { serverApi } from "@/lib/server-api";
import type { Category, Paged, ProductListItem } from "@/lib/types";

const filterKeys = ["search", "category", "minPrice", "maxPrice", "inStock", "sort"] as const;

const sortOptions = [
  ["newest", "Newest"],
  ["price_asc", "Price: low to high"],
  ["price_desc", "Price: high to low"],
  ["name", "Name"],
];

type Props = { searchParams: Promise<Record<string, string | string[] | undefined>> };

export default function ProductsPage({ searchParams }: Props) {
  return (
    <Suspense fallback={<Loading />}>
      <ProductList searchParams={searchParams} />
    </Suspense>
  );
}

async function ProductList({ searchParams }: Props) {
  const raw = await searchParams;
  const filters: Record<string, string> = {};
  for (const key of [...filterKeys, "page"]) {
    const value = Array.isArray(raw[key]) ? raw[key][0] : raw[key];
    if (value) filters[key] = value;
  }

  const [result, categories] = await Promise.all([
    serverApi<Paged<ProductListItem>>(`/products?${new URLSearchParams({ ...filters, pageSize: "12" })}`),
    serverApi<Category[]>("/categories"),
  ]);
  if (!result) throw new Error("Products could not be loaded");

  /** Link to this page with some filters changed. Changing a filter always returns to page 1. */
  const href = (changes: Record<string, string | undefined>) => {
    const next: Record<string, string | undefined> = { ...filters, page: undefined, ...changes };
    const query = new URLSearchParams(Object.entries(next).filter((e): e is [string, string] => !!e[1]));
    return query.size ? `/products?${query}` : "/products";
  };

  const categoryLink = (c: Category, depth: number) => (
    <li key={c.id}>
      <Link
        href={href({ category: c.slug })}
        style={{ paddingLeft: depth * 12 }}
        className={`block py-1 text-sm hover:text-brand-700 ${
          filters.category === c.slug ? "font-semibold text-brand-700" : "text-slate-700"
        }`}
      >
        {c.name}
      </Link>
      {c.children.length > 0 && <ul>{c.children.map((child) => categoryLink(child, depth + 1))}</ul>}
    </li>
  );

  return (
    <div className="grid gap-8 md:grid-cols-[220px_1fr]">
      <title>{filters.search ? `"${filters.search}" | MarketNest` : "Shop | MarketNest"}</title>

      <aside className="space-y-6">
        <div>
          <h2 className="mb-2 text-sm font-semibold uppercase tracking-wide text-slate-500">Categories</h2>
          <ul>
            <li>
              <Link
                href={href({ category: undefined })}
                className={`block py-1 text-sm hover:text-brand-700 ${!filters.category ? "font-semibold text-brand-700" : ""}`}
              >
                All products
              </Link>
            </li>
            {(categories ?? []).map((c) => categoryLink(c, 0))}
          </ul>
        </div>

        <form action="/products" className="space-y-3">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500">Filter</h2>
          {filters.search && <input type="hidden" name="search" value={filters.search} />}
          {filters.category && <input type="hidden" name="category" value={filters.category} />}
          <div className="flex items-center gap-2">
            <input name="minPrice" type="number" min="0" placeholder="Min $" defaultValue={filters.minPrice} aria-label="Minimum price" className={inputClass} />
            <input name="maxPrice" type="number" min="0" placeholder="Max $" defaultValue={filters.maxPrice} aria-label="Maximum price" className={inputClass} />
          </div>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" name="inStock" value="true" defaultChecked={filters.inStock === "true"} />
            In stock only
          </label>
          <select name="sort" defaultValue={filters.sort ?? "newest"} aria-label="Sort by" className={inputClass}>
            {sortOptions.map(([value, label]) => (
              <option key={value} value={value}>{label}</option>
            ))}
          </select>
          <div className="flex items-center gap-3">
            <Button type="submit" small>Apply</Button>
            <Link href="/products" className="text-sm text-slate-500 hover:text-slate-900">Clear all</Link>
          </div>
        </form>
      </aside>

      <section>
        <div className="mb-4 flex items-baseline justify-between">
          <h1 className="text-2xl font-semibold tracking-tight">
            {filters.search ? `Results for "${filters.search}"` : "All products"}
          </h1>
          <p className="text-sm text-slate-500">
            {result.totalCount} {result.totalCount === 1 ? "product" : "products"}
          </p>
        </div>

        {result.items.length === 0 ? (
          <Empty>No products match these filters.</Empty>
        ) : (
          <ProductGrid products={result.items} />
        )}

        {result.totalPages > 1 && (
          <nav className="mt-8 flex justify-center gap-2" aria-label="Pagination">
            {Array.from({ length: result.totalPages }, (_, i) => i + 1).map((page) => (
              <Link
                key={page}
                href={href({ page: page === 1 ? undefined : String(page) })}
                aria-current={page === result.page ? "page" : undefined}
                className={`rounded-lg border px-3 py-1.5 text-sm ${
                  page === result.page
                    ? "border-brand-600 bg-brand-600 text-white"
                    : "border-slate-300 bg-white hover:bg-slate-50"
                }`}
              >
                {page}
              </Link>
            ))}
          </nav>
        )}
      </section>
    </div>
  );
}
