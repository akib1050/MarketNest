"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

export function SectionNav({ links }: { links: [href: string, label: string][] }) {
  const pathname = usePathname();
  // The first link is the section root, so it is active only on an exact match.
  const isActive = (href: string, index: number) => (index === 0 ? pathname === href : pathname.startsWith(href));

  return (
    <nav className="mb-6 flex flex-wrap gap-1 border-b border-slate-200 text-sm font-medium">
      {links.map(([href, label], index) => (
        <Link
          key={href}
          href={href}
          className={`-mb-px whitespace-nowrap border-b-2 px-4 py-2 ${
            isActive(href, index)
              ? "border-brand-600 text-brand-700"
              : "border-transparent text-slate-600 hover:text-slate-900"
          }`}
        >
          {label}
        </Link>
      ))}
    </nav>
  );
}
