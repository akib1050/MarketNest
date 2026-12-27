import Link from "next/link";
import { money } from "@/lib/format";
import type { ProductListItem } from "@/lib/types";
import { ProductImage } from "./ui";

export function ProductCard({ product }: { product: ProductListItem }) {
  return (
    <Link
      href={`/products/${product.slug}`}
      className="group overflow-hidden rounded-xl border border-slate-200 bg-white transition hover:shadow-md"
    >
      <ProductImage src={product.imageUrl} alt={product.name} className="aspect-square w-full" />
      <div className="p-3">
        <p className="text-xs text-slate-500">{product.storeName}</p>
        <h3 className="mt-0.5 line-clamp-2 text-sm font-medium group-hover:text-brand-700">{product.name}</h3>
        <div className="mt-2 flex items-center justify-between">
          <span className="font-semibold tabular-nums">{money(product.price)}</span>
          {!product.inStock && <span className="text-xs text-red-700">Sold out</span>}
        </div>
      </div>
    </Link>
  );
}

export function ProductGrid({ products }: { products: ProductListItem[] }) {
  return (
    <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-4">
      {products.map((p) => (
        <ProductCard key={p.id} product={p} />
      ))}
    </div>
  );
}
