import { money } from "@/lib/format";
import type { Address, OrderItem } from "@/lib/types";
import { ProductImage } from "./ui";

export function OrderItems({ items }: { items: OrderItem[] }) {
  return (
    <ul className="divide-y divide-slate-100">
      {items.map((item) => (
        <li key={item.id} className="flex items-center gap-3 py-3 text-sm">
          <ProductImage src={item.imageUrl} alt="" className="h-12 w-12 shrink-0 rounded-md" />
          <div className="min-w-0 flex-1">
            <p className="font-medium">{item.productName}</p>
            <p className="text-slate-500">
              {item.variantName} · {item.sku} · {money(item.unitPrice)} × {item.quantity}
            </p>
          </div>
          <span className="tabular-nums">{money(item.lineTotal)}</span>
        </li>
      ))}
    </ul>
  );
}

export function AddressBlock({ address }: { address: Address }) {
  return (
    <address className="text-sm not-italic leading-6 text-slate-700">
      {address.fullName}
      <br />
      {address.line1}
      {address.line2 && <>, {address.line2}</>}
      <br />
      {address.city} {address.postalCode}, {address.country}
      <br />
      {address.phone}
    </address>
  );
}
