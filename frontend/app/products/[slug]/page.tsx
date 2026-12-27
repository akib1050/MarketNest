import Link from "next/link";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { Loading, ProductImage } from "@/components/ui";
import { serverApi } from "@/lib/server-api";
import type { ProductDetail } from "@/lib/types";
import { BuyBox } from "./buy-box";

type Props = { params: Promise<{ slug: string }> };

// Stock and price must be current, so the product is fetched per request and streamed in.
export default function ProductPage({ params }: Props) {
  return (
    <Suspense fallback={<Loading />}>
      <ProductContent params={params} />
    </Suspense>
  );
}

async function ProductContent({ params }: Props) {
  const { slug } = await params;
  const product = await serverApi<ProductDetail>(`/products/${encodeURIComponent(slug)}`);
  if (!product) notFound();

  return (
    <div>
      <title>{`${product.name} | MarketNest`}</title>
      <meta name="description" content={product.description} />

      <nav className="mb-4 text-sm text-slate-500">
        <Link href="/products" className="hover:text-brand-700">Shop</Link>
        {" / "}
        <Link href={`/products?category=${product.categorySlug}`} className="hover:text-brand-700">
          {product.categoryName}
        </Link>
      </nav>

      <div className="grid gap-10 md:grid-cols-2">
        <div className="space-y-3">
          <ProductImage src={product.images[0] ?? null} alt={product.name} className="aspect-square w-full rounded-xl" />
          {product.images.length > 1 && (
            <div className="grid grid-cols-4 gap-3">
              {product.images.slice(1).map((url) => (
                <ProductImage key={url} src={url} alt="" className="aspect-square w-full rounded-lg" />
              ))}
            </div>
          )}
        </div>

        <div>
          <p className="text-sm text-slate-500">
            {product.brand && <>{product.brand} · </>}Sold by {product.storeName}
          </p>
          <h1 className="mt-1 text-3xl font-semibold tracking-tight">{product.name}</h1>
          <p className="mt-4 whitespace-pre-line text-slate-700">{product.description}</p>
          <BuyBox product={product} />
        </div>
      </div>
    </div>
  );
}
