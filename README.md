# MarketNest — Full-Stack Multi-Vendor Marketplace

A complete business application: customers browse and buy, sellers run their own storefronts, and admins govern the platform. Built to demonstrate end-to-end full-stack delivery — UI, API, data, auth, payments, and deployment.

**Target clients:** e-commerce businesses, marketplace startups, teams hiring for full-stack development.

---

## 1. Tech Stack

| Layer | Technology |
|---|---|
| Frontend | Next.js (App Router), React, TypeScript, Tailwind CSS, shadcn/ui |
| State / data fetching | TanStack Query, Zustand (cart), React Hook Form + Zod |
| Backend | ASP.NET Core Web API (.NET 9), Clean Architecture, MediatR (CQRS) |
| Data access | Entity Framework Core, SQL Server |
| Auth | ASP.NET Core Identity, JWT access tokens + rotating refresh tokens |
| Payments | Stripe (Checkout + webhooks, test mode) |
| Caching / queues | Redis (cache, cart for guests), Hangfire (background jobs) |
| Real-time | SignalR (order status, notifications) |
| File storage | Azure Blob Storage (product images) |
| Testing | xUnit, FluentAssertions, Testcontainers, Playwright (E2E) |
| DevOps | Docker Compose, GitHub Actions, Serilog + OpenTelemetry |

---

## 2. User Roles

| Role | What they can do |
|---|---|
| **Guest** | Browse, search, add to cart, check out as guest |
| **Customer** | Everything a guest can, plus order history, wishlist, reviews, saved addresses |
| **Seller** | Manage own products, inventory, orders, payouts, and store profile |
| **Admin** | Manage users, sellers, categories, orders, disputes, and platform settings |

---

## 3. Core Features

### 3.1 Product Listing and Search
- Category tree with nested subcategories
- Product detail page: image gallery, variants (size/colour), stock status, seller info
- Full-text search with typo tolerance and autocomplete suggestions
- Filters: category, price range, rating, brand, availability, seller
- Sorting: relevance, price, newest, best-selling, top-rated
- Server-side pagination; SEO-friendly URLs and metadata

### 3.2 Shopping Cart
- Add, update quantity, remove; cart persists across sessions
- Guest cart (Redis) merges into the account cart on login
- Live stock and price validation on every cart view
- Cart grouped by seller, with per-seller shipping estimates
- Coupon code entry and discount preview

### 3.3 Checkout
- Multi-step flow: address → shipping method → payment → review
- Stripe payment with webhook-confirmed order creation
- Stock reservation during checkout, released on timeout
- Tax and shipping calculation
- Order confirmation page and email

### 3.4 Order Management
- Order lifecycle: `Pending → Paid → Processing → Shipped → Delivered` (plus `Cancelled`, `Refunded`)
- Multi-seller orders split into per-seller sub-orders
- Customer: order history, order detail, tracking, cancel, return request
- Real-time status updates via SignalR
- PDF invoice download

### 3.5 Seller Dashboard
- Sales overview: revenue, orders, top products, conversion charts
- Product CRUD with variants, images, and bulk CSV import/export
- Inventory management with low-stock alerts
- Order fulfilment: accept, pack, ship, add tracking number
- Payout history and commission breakdown
- Store profile: logo, banner, description, policies

### 3.6 Admin Panel
- Platform KPIs: GMV, active sellers, orders, new users
- User management: view, suspend, change roles
- Seller onboarding: review and approve/reject applications
- Product moderation queue
- Category, coupon, and commission-rate management
- Refund and dispute resolution
- Audit log of all admin actions

### 3.7 Authentication and Authorization
- Register, login, email verification, password reset
- JWT access token + rotating refresh token in an HttpOnly cookie
- Role-based and policy-based authorization (e.g. a seller can only edit *their own* products)
- Social login (Google)
- Two-factor authentication (TOTP) for sellers and admins
- Account lockout and rate limiting on auth endpoints

---

## 4. Additional Features

These go beyond the base brief and are what make the project stand out.

| Feature | Description |
|---|---|
| **Reviews and ratings** | Verified-purchase reviews with photos; seller replies; helpful votes |
| **Wishlist** | Save products; get notified on price drop or back-in-stock |
| **Coupons and promotions** | Percentage/fixed discounts, minimum spend, per-seller or platform-wide, flash sales with countdown |
| **Notifications** | In-app (SignalR) and email for order updates, low stock, new orders |
| **Buyer–seller messaging** | Real-time chat tied to a product or order |
| **Returns and refunds** | Customer return request → seller approval → Stripe refund |
| **Recommendations** | "Customers also bought" and recently viewed products |
| **AI product assistant** | Generates product descriptions for sellers; natural-language product search for buyers |
| **Analytics and reports** | Exportable sales reports (CSV/PDF) for sellers and admins |
| **Multi-currency and localisation** | Currency switcher and i18n-ready UI (English + one more language) |
| **Seller payouts** | Stripe Connect for automatic commission split and payouts |
| **Dark mode and PWA** | Theme toggle; installable, with offline browsing of visited pages |
| **Abandoned cart recovery** | Scheduled reminder email via Hangfire |

---

## 5. Architecture

```
┌──────────────────┐      HTTPS / JSON      ┌───────────────────────┐
│  Next.js (SSR)   │ ─────────────────────► │  ASP.NET Core Web API │
│  React client    │ ◄───── SignalR ─────── │  (Clean Architecture) │
└──────────────────┘                        └──────────┬────────────┘
                                                       │
                     ┌──────────────┬──────────────────┼──────────────┐
                     ▼              ▼                  ▼              ▼
                SQL Server        Redis            Hangfire     Stripe / Blob
```

### Backend layers
- **Domain** — entities, value objects, domain events, business rules
- **Application** — CQRS commands/queries, validators, DTOs, interfaces
- **Infrastructure** — EF Core, Identity, Stripe, email, blob storage
- **API** — controllers, middleware, filters, SignalR hubs

### Proposed folder structure

```
MarketNest/
├── README.md
├── docker-compose.yml
├── backend/
│   ├── src/
│   │   ├── MarketNest.Domain/
│   │   ├── MarketNest.Application/
│   │   ├── MarketNest.Infrastructure/
│   │   └── MarketNest.Api/
│   └── tests/
│       ├── MarketNest.UnitTests/
│       └── MarketNest.IntegrationTests/
└── frontend/
    ├── app/
    │   ├── (shop)/          # storefront: home, products, cart, checkout
    │   ├── (account)/       # orders, wishlist, profile
    │   ├── seller/          # seller dashboard
    │   └── admin/           # admin panel
    ├── components/
    ├── lib/
    └── e2e/
```

---

## 6. Data Model (Main Entities)

| Entity | Key fields |
|---|---|
| `User` | Id, Email, PasswordHash, Role, IsEmailVerified |
| `SellerProfile` | Id, UserId, StoreName, Status, CommissionRate |
| `Category` | Id, Name, Slug, ParentId |
| `Product` | Id, SellerId, CategoryId, Name, Slug, Description, Status |
| `ProductVariant` | Id, ProductId, Sku, Price, Stock, Attributes |
| `ProductImage` | Id, ProductId, Url, SortOrder |
| `Cart` / `CartItem` | UserId, VariantId, Quantity |
| `Order` | Id, CustomerId, Total, Status, ShippingAddress, PaymentIntentId |
| `SellerOrder` | Id, OrderId, SellerId, Subtotal, Status, TrackingNumber |
| `OrderItem` | Id, SellerOrderId, VariantId, UnitPrice, Quantity |
| `Payment` | Id, OrderId, Provider, Amount, Status |
| `Review` | Id, ProductId, CustomerId, Rating, Comment |
| `Coupon` | Id, Code, Type, Value, MinSpend, ExpiresAt, SellerId? |
| `Wishlist` | UserId, ProductId |
| `ReturnRequest` | Id, OrderItemId, Reason, Status |
| `Notification` | Id, UserId, Type, Payload, IsRead |
| `AuditLog` | Id, ActorId, Action, EntityType, EntityId, Timestamp |

---

## 7. API Overview

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register`, `/login`, `/refresh`, `/logout`, `/forgot-password` |
| Products | `GET /api/products`, `GET /api/products/{slug}`, `GET /api/products/search` |
| Categories | `GET /api/categories` |
| Cart | `GET /api/cart`, `POST /api/cart/items`, `PUT/DELETE /api/cart/items/{id}` |
| Checkout | `POST /api/checkout/session`, `POST /api/webhooks/stripe` |
| Orders | `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders/{id}/cancel` |
| Reviews | `GET/POST /api/products/{id}/reviews` |
| Seller | `/api/seller/products`, `/orders`, `/analytics`, `/payouts` |
| Admin | `/api/admin/users`, `/sellers`, `/products`, `/orders`, `/coupons`, `/audit-logs` |

All endpoints are documented with OpenAPI (Swagger UI / Scalar).

---

## 8. Non-Functional Requirements

- **Security:** OWASP Top 10 coverage, input validation, CSRF protection, rate limiting, secrets in environment variables
- **Performance:** Redis caching for catalogue reads, indexed queries, image optimisation, Lighthouse score 90+
- **Reliability:** idempotent payment webhooks, optimistic concurrency on stock, global error handling with ProblemDetails
- **Accessibility:** WCAG 2.1 AA, keyboard navigation, semantic HTML
- **Observability:** structured logging, health checks, request tracing
- **Testing:** unit tests for domain logic, integration tests for API, E2E for the purchase flow

---

## 9. Roadmap

| Phase | Scope |
|---|---|
| **1 — Foundation** | Solution setup, Docker, database schema, auth, roles |
| **2 — Catalogue** | Categories, products, variants, images, search and filters |
| **3 — Purchase flow** | Cart, checkout, Stripe, order creation, emails |
| **4 — Seller dashboard** | Product management, inventory, fulfilment, analytics |
| **5 — Admin panel** | Users, seller approval, moderation, coupons, audit log |
| **6 — Engagement** | Reviews, wishlist, notifications, messaging, returns |
| **7 — Polish** | AI assistant, recommendations, i18n, PWA, tests, CI/CD, deployment |

---

## 10. Getting Started

Needs the .NET 9 SDK, Node 20+, and SQL Server LocalDB (installed with Visual Studio).

```bash
# 1. API on http://localhost:5030 — creates, migrates and seeds the MarketNest database on first run
cd backend
dotnet run --project src/MarketNest.Api --launch-profile http

# 2. Storefront on http://localhost:3000 — proxies /api to the API
cd frontend
npm install
npm run dev

# Tests (integration tests use a separate MarketNest_IntegrationTests LocalDB database)
cd backend
dotnet test
```

Demo accounts, all with password `Passw0rd!`: `admin@marketnest.dev`, `seller@marketnest.dev`,
`seller2@marketnest.dev`, `customer@marketnest.dev`.

To use a different SQL Server, change `ConnectionStrings:Default` in
`backend/src/MarketNest.Api/appsettings.Development.json`.

### Deployment

| Part | Host | How |
|---|---|---|
| API | Render (free web service, Docker) | `render.yaml` Blueprint builds `backend/Dockerfile` |
| Database | Neon PostgreSQL (free, via the Vercel Marketplace) | Its unpooled URL goes in the Render env var `ConnectionStrings__Default` |
| Storefront | Vercel (Hobby) | Root directory `frontend`, env var `API_URL` = the Render API URL |

The API runs on SQL Server locally and on PostgreSQL in production: set `Database:Provider` to
`Postgres` and it uses `PostgresAppDbContext` and its own migrations in `Persistence/Migrations/Postgres`.
After changing the model, add a migration for each provider:

```bash
cd backend
dotnet ef migrations add <Name> --context AppDbContext --output-dir Persistence/Migrations \
  --project src/MarketNest.Infrastructure --startup-project src/MarketNest.Api
Database__Provider=Postgres ConnectionStrings__Default="Host=localhost;Database=x;Username=x;Password=x" \
dotnet ef migrations add <Name>Postgres --context PostgresAppDbContext --output-dir Persistence/Migrations/Postgres \
  --project src/MarketNest.Infrastructure --startup-project src/MarketNest.Api
```

Free-plan limit: the API sleeps after 15 minutes idle, and the first request then takes about a minute.

### Build status

| Area | Status |
|---|---|
| Auth (register, login, rotating refresh cookie, roles, lockout, rate limit) | Built |
| Catalogue (categories, search, filters, sorting, pagination, product page) | Built |
| Cart (server-side, stock checks) | Built — signed-in users only; guest cart not yet |
| Checkout and orders (per-seller split, stock decrement, cancel + restock) | Built — payment is a fake gateway, Stripe not yet |
| Seller dashboard (apply, stats, product CRUD with variants, fulfilment) | Built |
| Admin panel (stats, seller approval, users, orders, categories) | Built |
| Section 4 extras, email, Redis, SignalR, Hangfire, blob upload, Docker, CI | Not started |

The first version keeps dependencies light: plain application services instead of MediatR, and
React context + `fetch` instead of TanStack Query, Zustand and shadcn/ui.

---

## 11. What This Project Demonstrates

- Designing a multi-role business domain and translating it into a relational schema
- Building a layered, testable ASP.NET Core API
- Building a fast, SEO-friendly Next.js storefront with server and client components
- Secure authentication and fine-grained authorization
- Real payment integration with webhook handling
- Real-time features, background jobs, and caching
- Shipping production-ready software: tests, CI/CD, containers, observability
