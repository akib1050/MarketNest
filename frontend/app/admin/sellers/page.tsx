"use client";

import { AdminArea } from "@/components/areas";
import { useState } from "react";
import { Button, Card, Empty, ErrorNote, Loading, PageTitle, StatusBadge } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import { formatDate } from "@/lib/format";
import type { AdminSeller, SellerStatus } from "@/lib/types";

function AdminSellersContent() {
  const { data: sellers, error: loadError, loading, reload } = useApi<AdminSeller[]>("/admin/sellers");
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState<string | null>(null);

  const setStatus = async (seller: AdminSeller, status: SellerStatus) => {
    setBusyId(seller.id);
    setError("");
    try {
      await api(`/admin/sellers/${seller.id}/status`, { method: "PUT", body: { status } });
      reload();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusyId(null);
    }
  };

  // Applications waiting for a decision come first.
  const sorted = [...(sellers ?? [])].sort((a, b) => Number(b.status === "Pending") - Number(a.status === "Pending"));

  return (
    <>
      <PageTitle>Sellers</PageTitle>
      {loading && <Loading />}
      <ErrorNote>{error || loadError}</ErrorNote>
      {sellers?.length === 0 && <Empty>No one has applied to sell yet.</Empty>}
      <div className="space-y-3">
        {sorted.map((seller) => (
          <Card key={seller.id} className="flex flex-wrap items-center justify-between gap-4">
            <div className="min-w-0">
              <h2 className="flex items-center gap-3 font-semibold">
                {seller.storeName} <StatusBadge status={seller.status} />
              </h2>
              {seller.description && <p className="mt-1 text-sm text-slate-600">{seller.description}</p>}
              <p className="mt-1 text-xs text-slate-500">
                Applied {formatDate(seller.createdAt)} · {seller.productCount} product(s) ·{" "}
                {(seller.commissionRate * 100).toFixed(0)}% commission
              </p>
            </div>
            <div className="flex gap-2">
              {seller.status !== "Approved" && (
                <Button small disabled={busyId === seller.id} onClick={() => setStatus(seller, "Approved")}>
                  {seller.status === "Suspended" ? "Reinstate" : "Approve"}
                </Button>
              )}
              {seller.status === "Pending" && (
                <Button small variant="danger" disabled={busyId === seller.id} onClick={() => setStatus(seller, "Rejected")}>
                  Reject
                </Button>
              )}
              {seller.status === "Approved" && (
                <Button small variant="danger" disabled={busyId === seller.id} onClick={() => setStatus(seller, "Suspended")}>
                  Suspend
                </Button>
              )}
            </div>
          </Card>
        ))}
      </div>
    </>
  );
}

export default function AdminSellersPage() {
  return (
    <AdminArea>
      <AdminSellersContent />
    </AdminArea>
  );
}
