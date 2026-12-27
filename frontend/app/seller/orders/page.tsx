"use client";

import { SellerArea } from "@/components/areas";
import { useState } from "react";
import { AddressBlock, OrderItems } from "@/components/order-details";
import { Button, Card, Empty, ErrorNote, inputClass, Loading, PageTitle, StatusBadge } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { formatDate, money } from "@/lib/format";
import type { Paged, SellerOrder } from "@/lib/types";

function OrderCard({ order, onChanged }: { order: SellerOrder; onChanged: () => void }) {
  const [tracking, setTracking] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const act = async (action: "process" | "ship" | "deliver") => {
    setBusy(true);
    setError("");
    try {
      await api(`/seller/orders/${order.id}/${action}`, {
        method: "POST",
        body: action === "ship" ? { trackingNumber: tracking } : undefined,
      });
      onChanged();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="flex items-center gap-3 font-semibold">
            {order.orderNumber} <StatusBadge status={order.status} />
          </h2>
          <p className="text-sm text-slate-500">{formatDate(order.createdAt)}</p>
        </div>
        <p className="font-semibold tabular-nums">{money(order.subtotal)}</p>
      </div>

      <div className="mt-3 grid gap-4 md:grid-cols-[1fr_240px]">
        <OrderItems items={order.items} />
        <div>
          <p className="mb-1 text-xs font-semibold uppercase tracking-wide text-slate-500">Ship to</p>
          <AddressBlock address={order.shippingAddress} />
          {order.trackingNumber && <p className="mt-2 text-sm text-slate-600">Tracking: {order.trackingNumber}</p>}
        </div>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-3">
        {order.status === "Paid" && (
          <Button small disabled={busy} onClick={() => act("process")}>Start processing</Button>
        )}
        {order.status === "Processing" && (
          <form
            className="flex flex-wrap items-center gap-2"
            onSubmit={(e) => {
              e.preventDefault();
              act("ship");
            }}
          >
            <input
              value={tracking}
              onChange={(e) => setTracking(e.target.value)}
              placeholder="Tracking number"
              aria-label="Tracking number"
              required
              maxLength={100}
              className={`${inputClass} w-56`}
            />
            <Button small type="submit" disabled={busy}>Mark as shipped</Button>
          </form>
        )}
        {order.status === "Shipped" && (
          <Button small disabled={busy} onClick={() => act("deliver")}>Mark as delivered</Button>
        )}
      </div>
      <div className="mt-3">
        <ErrorNote>{error}</ErrorNote>
      </div>
    </Card>
  );
}

function SellerOrdersContent() {
  const { data, error, loading, reload } = useApi<Paged<SellerOrder>>("/seller/orders?pageSize=48");

  return (
    <>
      <PageTitle>Orders</PageTitle>
      {loading && <Loading />}
      <ErrorNote>{error}</ErrorNote>
      {data?.items.length === 0 && <Empty>No orders yet. They will appear here as soon as a customer checks out.</Empty>}
      <div className="space-y-4">
        {data?.items.map((order) => <OrderCard key={order.id} order={order} onChanged={reload} />)}
      </div>
    </>
  );
}

export default function SellerOrdersPage() {
  return (
    <SellerArea>
      <SellerOrdersContent />
    </SellerArea>
  );
}
