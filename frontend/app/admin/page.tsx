"use client";

import { AdminArea } from "@/components/areas";
import Link from "next/link";
import { ErrorNote, Loading, Stat } from "@/components/ui";
import { useApi } from "@/lib/api";
import { money } from "@/lib/format";
import type { AdminStats } from "@/lib/types";

function AdminOverviewContent() {
  const { data, error, loading } = useApi<AdminStats>("/admin/stats");

  if (loading) return <Loading />;
  if (!data) return <ErrorNote>{error}</ErrorNote>;

  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Stat label="Gross merchandise value" value={money(data.grossMerchandiseValue)} hint={`${data.orderCount} paid orders`} />
        <Stat label="Users" value={data.userCount} />
        <Stat label="Active sellers" value={data.activeSellerCount} />
        <Stat label="Active products" value={data.activeProductCount} />
        <Stat label="Seller applications waiting" value={data.pendingSellerCount} />
      </div>
      {data.pendingSellerCount > 0 && (
        <Link href="/admin/sellers" className="text-sm font-medium text-brand-700 hover:underline">
          Review seller applications →
        </Link>
      )}
    </div>
  );
}

export default function AdminOverviewPage() {
  return (
    <AdminArea>
      <AdminOverviewContent />
    </AdminArea>
  );
}
