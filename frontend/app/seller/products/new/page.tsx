import { SellerArea } from "@/components/areas";
import { ProductForm } from "@/components/product-form";
import { PageTitle } from "@/components/ui";

function NewProductContent() {
  return (
    <>
      <PageTitle>Add product</PageTitle>
      <ProductForm />
    </>
  );
}

export default function NewProductPage() {
  return (
    <SellerArea>
      <NewProductContent />
    </SellerArea>
  );
}
