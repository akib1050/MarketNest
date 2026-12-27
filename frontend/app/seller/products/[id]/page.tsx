"use client";

import { SellerArea } from "@/components/areas";
import { useParams } from "next/navigation";
import { ProductForm } from "@/components/product-form";
import { ErrorNote, Loading, PageTitle } from "@/components/ui";
import { useApi } from "@/lib/api";
import type { SellerProduct } from "@/lib/types";

function EditProductContent() {
  const { id } = useParams<{ id: string }>();
  const { data: product, error, loading } = useApi<SellerProduct>(`/seller/products/${id}`);

  return (
    <>
      <PageTitle>Edit product</PageTitle>
      {loading && <Loading />}
      <ErrorNote>{error}</ErrorNote>
      {product && <ProductForm key={product.id} product={product} />}
    </>
  );
}

export default function EditProductPage() {
  return (
    <SellerArea>
      <EditProductContent />
    </SellerArea>
  );
}
