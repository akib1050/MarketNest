"use client";

import { AdminArea } from "@/components/areas";
import { useState, type FormEvent } from "react";
import { Button, Card, ErrorNote, Field, inputClass, Loading, PageTitle } from "@/components/ui";
import { api, useApi } from "@/lib/api";
import type { Category } from "@/lib/types";

function AdminCategoriesContent() {
  const { data: categories, error: loadError, loading, reload } = useApi<Category[]>("/categories");
  const [error, setError] = useState("");

  const create = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    setError("");
    try {
      await api("/admin/categories", { body: { name: form.get("name"), parentId: form.get("parentId") || null } });
      formElement.reset();
      reload();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const remove = async (category: Category) => {
    setError("");
    try {
      await api(`/admin/categories/${category.id}`, { method: "DELETE" });
      reload();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const row = (category: Category, depth: number) => (
    <li key={category.id}>
      <div className="flex items-center justify-between py-2 text-sm" style={{ paddingLeft: depth * 20 }}>
        <span className={depth === 0 ? "font-medium" : ""}>{category.name}</span>
        <button onClick={() => remove(category)} className="text-slate-500 hover:text-red-700">Delete</button>
      </div>
      {category.children.length > 0 && <ul>{category.children.map((child) => row(child, depth + 1))}</ul>}
    </li>
  );

  return (
    <>
      <PageTitle>Categories</PageTitle>
      <div className="grid gap-6 md:grid-cols-[1fr_320px]">
        <Card>
          {loading && <Loading />}
          <ErrorNote>{error || loadError}</ErrorNote>
          <ul className="divide-y divide-slate-100">{categories?.map((c) => row(c, 0))}</ul>
        </Card>

        <Card className="h-fit">
          <h2 className="mb-4 font-semibold">Add a category</h2>
          <form onSubmit={create} className="space-y-4">
            <Field label="Name" name="name" required maxLength={100} />
            <label className="block text-sm">
              <span className="mb-1 block font-medium text-slate-700">Parent</span>
              <select name="parentId" defaultValue="" className={inputClass}>
                <option value="">None (top level)</option>
                {categories?.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </select>
            </label>
            <Button type="submit">Add category</Button>
          </form>
        </Card>
      </div>
    </>
  );
}

export default function AdminCategoriesPage() {
  return (
    <AdminArea>
      <AdminCategoriesContent />
    </AdminArea>
  );
}
