"use client";

import Link from "next/link";
import { useParams, useSearchParams } from "next/navigation";
import { useState } from "react";
import { AddressBlock, OrderItems } from "@/components/order-details";
import { RequireAuth } from "@/components/session";
import { Button, Card, ErrorNote, Loading, StatusBadge } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { formatDate, money } from "@/lib/format";
import type { Order } from "@/lib/types";

function OrderView() {
  const { id } = useParams<{ id: string }>();
  const justPlaced = useSearchParams().get("placed") === "1";
  const { data: order, error: loadError, loading, setData } = useApi<Order>(`/orders/${id}`);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  if (loading) return <Loading />;
  if (!order) return <ErrorNote>{loadError}</ErrorNote>;

  const cancel = async () => {
    if (!window.confirm("Cancel this order? Your payment will be refunded.")) return;
    setBusy(true);
    setError("");
    try {
      setData(await api<Order>(`/orders/${order.id}/cancel`, { method: "POST" }));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="space-y-6">
      {justPlaced && (
        <p className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
          Thank you. Your order has been placed.
        </p>
      )}

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <Link href="/account/orders" className="text-sm text-slate-500 hover:text-brand-700">← All orders</Link>
          <h1 className="mt-1 flex items-center gap-3 text-2xl font-semibold tracking-tight">
            {order.orderNumber} <StatusBadge status={order.status} />
          </h1>
          <p className="text-sm text-slate-500">Placed {formatDate(order.createdAt)}</p>
        </div>
        {order.status === "Paid" && (
          <Button variant="danger" onClick={cancel} disabled={busy}>
            {busy ? "Cancelling…" : "Cancel order"}
          </Button>
        )}
      </div>
      <ErrorNote>{error}</ErrorNote>

      <div className="grid gap-6 lg:grid-cols-[1fr_300px]">
        <div className="space-y-4">
          {order.sellerOrders.map((part) => (
            <Card key={part.id}>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h2 className="font-semibold">Sold by {part.storeName}</h2>
                <StatusBadge status={part.status} />
              </div>
              {part.trackingNumber && (
                <p className="mt-1 text-sm text-slate-600">Tracking number: {part.trackingNumber}</p>
              )}
              <div className="mt-2">
                <OrderItems items={part.items} />
              </div>
            </Card>
          ))}
        </div>

        <div className="space-y-4">
          <Card>
            <h2 className="mb-2 font-semibold">Shipping to</h2>
            <AddressBlock address={order.shippingAddress} />
          </Card>
          <Card className="flex justify-between font-semibold">
            <span>Total</span>
            <span className="tabular-nums">{money(order.total)}</span>
          </Card>
        </div>
      </div>
    </div>
  );
}

export default function OrderPage() {
  return (
    <RequireAuth>
      <OrderView />
    </RequireAuth>
  );
}
