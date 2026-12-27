"use client";

import { AdminArea } from "@/components/areas";
import { useState } from "react";
import { useSession } from "@/components/session";
import { Button, ErrorNote, inputClass, Loading, PageTitle } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import type { AdminUser, Paged } from "@/lib/types";

function AdminUsersContent() {
  const { user: me } = useSession();
  const [search, setSearch] = useState("");
  const { data, error: loadError, loading, reload } = useApi<Paged<AdminUser>>(
    `/admin/users?pageSize=100&search=${encodeURIComponent(search)}`,
  );
  const [error, setError] = useState("");

  const setSuspended = async (user: AdminUser, suspended: boolean) => {
    if (suspended && !window.confirm(`Suspend ${user.email}? They will be signed out and unable to sign in.`)) return;
    setError("");
    try {
      await api(`/admin/users/${user.id}/${suspended ? "suspend" : "unsuspend"}`, { method: "POST" });
      reload();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <>
      <PageTitle
        action={
          <form
            onSubmit={(e) => {
              e.preventDefault();
              setSearch(String(new FormData(e.currentTarget).get("q") ?? ""));
            }}
          >
            <input name="q" type="search" placeholder="Search name or email…" aria-label="Search users" className={`${inputClass} w-64`} />
          </form>
        }
      >
        Users
      </PageTitle>
      <ErrorNote>{error || loadError}</ErrorNote>
      {loading && <Loading />}
      {data && (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-slate-200 text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">User</th>
                <th className="px-4 py-3">Roles</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {data.items.map((u) => (
                <tr key={u.id}>
                  <td className="px-4 py-3">
                    <p className="font-medium">{u.fullName}</p>
                    <p className="text-slate-500">{u.email}</p>
                  </td>
                  <td className="px-4 py-3">{u.roles.join(", ")}</td>
                  <td className={`px-4 py-3 ${u.suspended ? "text-red-700" : "text-slate-600"}`}>
                    {u.suspended ? "Suspended" : "Active"}
                  </td>
                  <td className="px-4 py-3 text-right">
                    {u.id !== me?.id && !u.roles.includes("Admin") && (
                      <Button small variant={u.suspended ? "secondary" : "danger"} onClick={() => setSuspended(u, !u.suspended)}>
                        {u.suspended ? "Unsuspend" : "Suspend"}
                      </Button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {data.items.length === 0 && <p className="px-4 py-8 text-center text-sm text-slate-500">No users found.</p>}
        </div>
      )}
    </>
  );
}

export default function AdminUsersPage() {
  return (
    <AdminArea>
      <AdminUsersContent />
    </AdminArea>
  );
}
