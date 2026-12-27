import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode } from "react";
import type { OrderStatus, ProductStatus, SellerStatus } from "@/lib/types";

const buttonStyles = {
  primary: "bg-brand-600 text-white hover:bg-brand-700",
  secondary: "border border-slate-300 bg-white text-slate-800 hover:bg-slate-50",
  danger: "border border-red-200 bg-white text-red-700 hover:bg-red-50",
};

export function buttonClass(variant: keyof typeof buttonStyles = "primary", small = false) {
  return `inline-flex items-center justify-center rounded-lg font-medium transition disabled:cursor-not-allowed disabled:opacity-50 ${
    small ? "px-3 py-1.5 text-sm" : "px-4 py-2.5 text-sm"
  } ${buttonStyles[variant]}`;
}

export function Button({
  variant = "primary",
  small = false,
  className = "",
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: keyof typeof buttonStyles; small?: boolean }) {
  return <button {...props} className={`${buttonClass(variant, small)} ${className}`} />;
}

export const inputClass =
  "w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-brand-600 focus:ring-2 focus:ring-brand-100";

export function Field({ label, ...props }: InputHTMLAttributes<HTMLInputElement> & { label: string }) {
  return (
    <label className="block text-sm">
      <span className="mb-1 block font-medium text-slate-700">{label}</span>
      <input {...props} className={inputClass} />
    </label>
  );
}

export function Card({ children, className = "" }: { children: ReactNode; className?: string }) {
  return <div className={`rounded-xl border border-slate-200 bg-white p-5 ${className}`}>{children}</div>;
}

export function PageTitle({ children, action }: { children: ReactNode; action?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
      <h1 className="text-2xl font-semibold tracking-tight">{children}</h1>
      {action}
    </div>
  );
}

export function ErrorNote({ children }: { children?: ReactNode }) {
  if (!children) return null;
  return (
    <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
      {children}
    </p>
  );
}

export function Loading() {
  return <p className="py-12 text-center text-sm text-slate-500">Loading…</p>;
}

export function Empty({ children }: { children: ReactNode }) {
  return (
    <div className="rounded-xl border border-dashed border-slate-300 px-6 py-12 text-center text-sm text-slate-600">
      {children}
    </div>
  );
}

const statusColors: Record<string, string> = {
  Pending: "bg-amber-100 text-amber-800",
  Paid: "bg-sky-100 text-sky-800",
  Processing: "bg-indigo-100 text-indigo-800",
  Shipped: "bg-violet-100 text-violet-800",
  Delivered: "bg-emerald-100 text-emerald-800",
  Approved: "bg-emerald-100 text-emerald-800",
  Active: "bg-emerald-100 text-emerald-800",
  Draft: "bg-slate-100 text-slate-700",
  Cancelled: "bg-slate-100 text-slate-700",
  Archived: "bg-slate-100 text-slate-700",
  Refunded: "bg-slate-100 text-slate-700",
  Rejected: "bg-red-100 text-red-800",
  Suspended: "bg-red-100 text-red-800",
};

export function StatusBadge({ status }: { status: OrderStatus | SellerStatus | ProductStatus }) {
  return (
    <span className={`inline-block rounded-full px-2.5 py-0.5 text-xs font-medium ${statusColors[status] ?? ""}`}>
      {status}
    </span>
  );
}

export function Stat({ label, value, hint }: { label: string; value: ReactNode; hint?: string }) {
  return (
    <Card>
      <p className="text-sm text-slate-500">{label}</p>
      <p className="mt-1 text-2xl font-semibold tabular-nums">{value}</p>
      {hint && <p className="mt-1 text-xs text-slate-500">{hint}</p>}
    </Card>
  );
}

export function ProductImage({ src, alt, className = "" }: { src: string | null; alt: string; className?: string }) {
  return src ? (
    // eslint-disable-next-line @next/next/no-img-element -- sellers supply arbitrary image hosts
    <img src={src} alt={alt} loading="lazy" className={`bg-slate-100 object-cover ${className}`} />
  ) : (
    <div className={`flex items-center justify-center bg-slate-100 text-xs text-slate-400 ${className}`}>No image</div>
  );
}
