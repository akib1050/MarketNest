"use client";

import Link from "next/link";
import { RequireAuth } from "@/components/session";
import { Card, Empty, ErrorNote, Loading, PageTitle, StatusBadge } from "@/components/ui";
import { useApi } from "@/lib/api";
import { formatDate, money } from "@/lib/format";
import type { OrderSummary, Paged } from "@/lib/types";

function OrderList() {
  const { data, error, loading } = useApi<Paged<OrderSummary>>("/orders?pageSize=48");

  if (loading) return <Loading />;
  if (!data) return <ErrorNote>{error}</ErrorNote>;
  if (data.items.length === 0) {
    return (
      <Empty>
        You have not ordered anything yet. <Link href="/products" className="font-medium text-brand-700 underline">Start shopping</Link>
      </Empty>
    );
  }

  return (
    <div className="space-y-3">
      {data.items.map((order) => (
        <Link key={order.id} href={`/account/orders/${order.id}`} className="block">
          <Card className="flex flex-wrap items-center justify-between gap-3 transition hover:shadow-md">
            <div>
              <p className="font-medium">{order.orderNumber}</p>
              <p className="text-sm text-slate-500">
                {formatDate(order.createdAt)} · {order.itemCount} {order.itemCount === 1 ? "item" : "items"}
              </p>
            </div>
            <div className="flex items-center gap-4">
              <StatusBadge status={order.status} />
              <span className="font-semibold tabular-nums">{money(order.total)}</span>
            </div>
          </Card>
        </Link>
      ))}
    </div>
  );
}

export default function OrdersPage() {
  return (
    <>
      <PageTitle>Your orders</PageTitle>
      <RequireAuth>
        <OrderList />
      </RequireAuth>
    </>
  );
}
