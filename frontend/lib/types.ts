export type Paged<T> = { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number };

export type User = { id: string; email: string; fullName: string; roles: string[] };
export type AuthResponse = { accessToken: string; expiresAt: string; user: User };

export type Category = { id: string; name: string; slug: string; parentId: string | null; children: Category[] };

export type ProductListItem = {
  id: string; name: string; slug: string; brand: string | null; price: number; imageUrl: string | null;
  inStock: boolean; storeName: string; categoryName: string;
};
export type Variant = { id: string; sku: string; name: string; price: number; stock: number };
export type ProductDetail = {
  id: string; name: string; slug: string; description: string; brand: string | null;
  categoryName: string; categorySlug: string; sellerId: string; storeName: string;
  images: string[]; variants: Variant[];
};

export type CartItem = {
  id: string; variantId: string; productName: string; productSlug: string; variantName: string;
  imageUrl: string | null; storeName: string; unitPrice: number; quantity: number; stock: number;
  available: boolean; lineTotal: number;
};
export type Cart = { items: CartItem[]; itemCount: number; subtotal: number };

export type OrderStatus = "Pending" | "Paid" | "Processing" | "Shipped" | "Delivered" | "Cancelled" | "Refunded";
export type Address = {
  fullName: string; line1: string; line2: string | null; city: string; postalCode: string; country: string; phone: string;
};
export type OrderItem = {
  id: string; productName: string; variantName: string; sku: string; imageUrl: string | null;
  unitPrice: number; quantity: number; lineTotal: number;
};
export type SellerOrderPart = {
  id: string; sellerId: string; storeName: string; subtotal: number; status: OrderStatus;
  trackingNumber: string | null; items: OrderItem[];
};
export type Order = {
  id: string; orderNumber: string; total: number; status: OrderStatus; createdAt: string;
  shippingAddress: Address; sellerOrders: SellerOrderPart[];
};
export type OrderSummary = {
  id: string; orderNumber: string; total: number; status: OrderStatus; createdAt: string; itemCount: number;
};

export type SellerStatus = "Pending" | "Approved" | "Rejected" | "Suspended";
export type SellerProfile = {
  id: string; storeName: string; slug: string; description: string | null; status: SellerStatus; commissionRate: number;
};
export type SellerDashboard = {
  revenue: number; earnings: number; orderCount: number; openOrderCount: number; productCount: number; lowStockCount: number;
};
export type ProductStatus = "Draft" | "Active" | "Archived";
export type SellerProduct = {
  id: string; name: string; slug: string; description: string; brand: string | null; categoryId: string;
  categoryName: string; status: ProductStatus; images: string[]; variants: Variant[]; totalStock: number;
};
export type SellerOrder = {
  id: string; orderNumber: string; createdAt: string; status: OrderStatus; subtotal: number;
  trackingNumber: string | null; shippingAddress: Address; items: OrderItem[];
};

export type AdminStats = {
  grossMerchandiseValue: number; orderCount: number; userCount: number; activeSellerCount: number;
  pendingSellerCount: number; activeProductCount: number;
};
export type AdminSeller = {
  id: string; userId: string; storeName: string; description: string | null; status: SellerStatus;
  commissionRate: number; createdAt: string; productCount: number;
};
export type AdminUser = { id: string; email: string; fullName: string; roles: string[]; suspended: boolean };
export type AdminOrder = {
  id: string; orderNumber: string; total: number; status: OrderStatus; createdAt: string;
  customerName: string; sellerCount: number;
};
