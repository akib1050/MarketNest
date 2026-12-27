"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useSession } from "./session";

export function Header() {
  const { ready, user, cartCount, signOut } = useSession();
  const router = useRouter();

  return (
    <header className="sticky top-0 z-10 border-b border-slate-200 bg-white/95 backdrop-blur">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-6 gap-y-3 px-4 py-3">
        <Link href="/" className="text-xl font-bold tracking-tight text-brand-700">
          MarketNest
        </Link>

        <form action="/products" className="order-last w-full sm:order-none sm:w-auto sm:flex-1">
          <input
            type="search"
            name="search"
            placeholder="Search products…"
            aria-label="Search products"
            className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm outline-none focus:border-brand-600 focus:bg-white"
          />
        </form>

        <nav className="ml-auto flex items-center gap-4 text-sm font-medium text-slate-700">
          <Link href="/products" className="hover:text-brand-700">Shop</Link>
          {user && (
            <>
              <Link href="/account/orders" className="hover:text-brand-700">Orders</Link>
              <Link href="/seller" className="hover:text-brand-700">Sell</Link>
              {user.roles.includes("Admin") && <Link href="/admin" className="hover:text-brand-700">Admin</Link>}
            </>
          )}
          <Link href="/cart" className="hover:text-brand-700">
            Cart
            {cartCount > 0 && (
              <span className="ml-1 rounded-full bg-brand-600 px-1.5 py-0.5 text-xs text-white">{cartCount}</span>
            )}
          </Link>
          {ready &&
            (user ? (
              <button
                onClick={async () => {
                  await signOut();
                  router.push("/");
                }}
                className="text-slate-500 hover:text-slate-900"
              >
                Sign out
              </button>
            ) : (
              <Link href="/login" className="rounded-lg bg-brand-600 px-3 py-1.5 text-white hover:bg-brand-700">
                Sign in
              </Link>
            ))}
        </nav>
      </div>
    </header>
  );
}
