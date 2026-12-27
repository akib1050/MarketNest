"use client";

import { AdminArea } from "@/components/areas";
import { useState } from "react";
import { AddressBlock, OrderItems } from "@/components/order-details";
import { Card, ErrorNote, inputClass, Loading, PageTitle, StatusBadge } from "@/components/ui";
import { useApi } from "@/lib/api";
import { formatDate, money } from "@/lib/format";
import type { AdminOrder, Order, OrderStatus, Paged } from "@/lib/types";

const statuses: OrderStatus[] = ["Paid", "Processing", "Shipped", "Delivered", "Cancelled"];

function OrderDetail({ id }: { id: string }) {
  const { data: order, error, loading } = useApi<Order>(`/admin/orders/${id}`);
  if (loading) return <Loading />;
  if (!order) return <ErrorNote>{error}</ErrorNote>;

  return (
    <div className="grid gap-4 border-t border-slate-100 pt-4 md:grid-cols-[1fr_240px]">
      <div className="space-y-4">
        {order.sellerOrders.map((part) => (
          <div key={part.id}>
            <p className="flex items-center gap-2 text-sm font-medium">
              {part.storeName} <StatusBadge status={part.status} />
              {part.trackingNumber && <span className="font-normal text-slate-500">Tracking: {part.trackingNumber}</span>}
            </p>
            <OrderItems items={part.items} />
          </div>
        ))}
      </div>
      <div>
        <p className="mb-1 text-xs font-semibold uppercase tracking-wide text-slate-500">Ship to</p>
        <AddressBlock address={order.shippingAddress} />
      </div>
    </div>
  );
}

function AdminOrdersContent() {
  const [status, setStatus] = useState("");
  const [openId, setOpenId] = useState<string | null>(null);
  const { data, error, loading } = useApi<Paged<AdminOrder>>(`/admin/orders?pageSize=48${status && `&status=${status}`}`);

  return (
    <>
      <PageTitle
        action={
          <select value={status} onChange={(e) => setStatus(e.target.value)} aria-label="Filter by status" className={`${inputClass} w-44`}>
            <option value="">All statuses</option>
            {statuses.map((s) => (
              <option key={s} value={s}>{s}</option>
            ))}
          </select>
        }
      >
        Orders
      </PageTitle>
      {loading && <Loading />}
      <ErrorNote>{error}</ErrorNote>
      {data?.items.length === 0 && <p className="py-8 text-center text-sm text-slate-500">No orders found.</p>}
      <div className="space-y-3">
        {data?.items.map((order) => (
          <Card key={order.id} className="space-y-4">
            <button
              onClick={() => setOpenId(openId === order.id ? null : order.id)}
              aria-expanded={openId === order.id}
              className="flex w-full flex-wrap items-center justify-between gap-3 text-left"
            >
              <div>
                <p className="font-medium">{order.orderNumber}</p>
                <p className="text-sm text-slate-500">
                  {order.customerName} · {formatDate(order.createdAt)} · {order.sellerCount} seller(s)
                </p>
              </div>
              <div className="flex items-center gap-4">
                <StatusBadge status={order.status} />
                <span className="font-semibold tabular-nums">{money(order.total)}</span>
              </div>
            </button>
            {openId === order.id && <OrderDetail id={order.id} />}
          </Card>
        ))}
      </div>
    </>
  );
}

export default function AdminOrdersPage() {
  return (
    <AdminArea>
      <AdminOrdersContent />
    </AdminArea>
  );
}
