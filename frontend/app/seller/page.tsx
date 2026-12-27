"use client";

import { SellerArea } from "@/components/areas";
import Link from "next/link";
import { ErrorNote, Loading, Stat } from "@/components/ui";
import { useApi } from "@/lib/api";
import { money } from "@/lib/format";
import type { SellerDashboard } from "@/lib/types";

function SellerOverviewContent() {
  const { data, error, loading } = useApi<SellerDashboard>("/seller/dashboard");

  if (loading) return <Loading />;
  if (!data) return <ErrorNote>{error}</ErrorNote>;

  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Stat label="Sales" value={money(data.revenue)} hint={`${data.orderCount} orders`} />
        <Stat label="Your earnings" value={money(data.earnings)} hint="After marketplace commission" />
        <Stat label="Orders to fulfil" value={data.openOrderCount} />
        <Stat label="Products listed" value={data.productCount} />
        <Stat label="Low on stock" value={data.lowStockCount} hint="Variants with 5 or fewer left" />
      </div>
      <div className="flex gap-4 text-sm font-medium text-brand-700">
        <Link href="/seller/orders" className="hover:underline">Go to orders →</Link>
        <Link href="/seller/products/new" className="hover:underline">Add a product →</Link>
      </div>
    </div>
  );
}

export default function SellerOverviewPage() {
  return (
    <SellerArea>
      <SellerOverviewContent />
    </SellerArea>
  );
}
