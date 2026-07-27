# IMS — Chaperon Inventory Management System

A full-featured Inventory Management System built for a cosmetics business: products with attribute-based variants (size, shade, type), batch tracking with expiry dates, FEFO (first-expired-first-out) sales allocation, and pack conversion (repack 2 × 5ml into 1 × 10ml and back). Designed and maintained by a solo developer with a focus on simple architecture, low file count, and minimal user hassle.

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| ORM | Entity Framework Core (SQL Server / LocalDB) |
| Auth | ASP.NET Core Identity |
| Mapping | AutoMapper |
| UI | Bootstrap 5, Font Awesome, Chart.js, jQuery |
| Barcode / QR | ZXing.Net |

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (ships with Visual Studio) or any SQL Server instance
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`

### Setup & Run

```powershell
# 1. Clone
git clone https://github.com/ShadmanAbir/IMS-Chaperon-.git
cd IMS-Chaperon-

# 2. (Optional) point the connection string somewhere else in appsettings.json
#    Default: Server=(localdb)\mssqllocaldb;Database=IMS

# 3. Create / update the database
dotnet ef database update

# 4. Run
dotnet run
```

The app listens on `http://localhost:5233` (see `Properties/launchSettings.json`).

### Default Login

An admin account is created automatically on first run:

| Field | Value |
|---|---|
| Email | `admin@ims.com` |
| Password | `Admin@123` |

> ⚠️ Change this password before any production deployment. Public registration is disabled by design.

### Seed Data

- Demo cosmetics data (attributes, products with variants, batches with staggered expiries, opening stock, a pack-conversion rule) can be seeded by visiting `GET /seed` while the app is running (development helper — it clears existing business data first).

## Project Structure

```
Controllers/    MVC controllers (one per business area + BaseController)
Models/         EF Core entities (Product, ProductVariant, Batch, Inventory, PackConversion, ...)
ViewModels/     Screen-facing models
Services/       Business logic (TransactionService, InventoryService, PackConversionService, ...)
Data/           ApplicationDbContext + DatabaseSeeder
Migrations/     EF Core migrations (single squashed InitialCreate)
Views/          Razor views (Bootstrap 5 themed)
wwwroot/        Static assets + generated product images/barcodes/QR codes
```

## Feature Roadmap & Status

### ✅ Completed

| Feature | Notes |
|---|---|
| Master data CRUD | Customers, Vendors, Warehouses, Products |
| Authentication | Identity login, auto-created admin, register button removed |
| Attribute catalog | Admin-defined attributes (Size, Shade, Type, ...) with values |
| Product variants | Variants composed from attribute values, per-variant SKU/barcode/prices/reorder level |
| Batch & expiry tracking | Batches created per purchase line, expiry stored and surfaced everywhere |
| Purchase workflow | Multi-item purchases with variant, batch number & expiry per line |
| Sale workflow | FEFO batch auto-allocation with per-line manual batch override |
| Inventory tracking | Piece-based stock per variant / warehouse / batch, expiry badges |
| Pack conversion (repack) | Rules like 2 × 5ml = 1 × 10ml, executable in both directions with audit trail |
| Inventory adjustments | Damaged / expired / stock-correction adjustments on specific batches |
| Searchable dropdowns | Customers/vendors by name or phone, variants by product + attribute values |
| Customer/Vendor ledger | Transaction history, due / advance / balance on details pages |
| Due & advance at POS | Live balance + due shown while creating purchases and sales |
| Barcode & QR | Generated per variant, printable barcode page, barcode scan at POS |
| Basic receipt | Simple HTML receipt (placeholder until the real receipt is sampled) |
| Dashboards | Piece-based stats plus expired / expiring 30d / expiring 90d widgets |
| Responsive UI | Professional Bootstrap 5 theme, mobile/tablet friendly |

### 🚧 Planned / In Progress

| Feature | Status | Notes |
|---|---|---|
| Automatic warehouse recommendation | Planned | Currently manual warehouse selection only |
| Final receipt design | Waiting on input | Will be rebuilt from the client's actual paper receipt |
| Roles & permissions | Planned | Single admin user for now |
| Payment collection module | Planned | Standalone due-payment entry outside purchase/sale |
| Reports & export | Planned | Date-range sales/purchase/stock reports, PDF/Excel export |
| Expiry notifications | Planned | Proactive alerts before batches expire |
| AutoMapper upgrade | Planned | v12.0.1 has a known advisory (NU1903); upgrade pending license review |
| Nullable-warning cleanup | Planned | Non-blocking compiler warnings to be addressed |

## Development Notes

- Migrations were squashed into a single `InitialCreate` (2026-07) — for a fresh database just run `dotnet ef database update`.
- Sales consume stock FEFO: earliest expiry first, batches without expiry last; a specific batch can be chosen per sale line to override.
- Barcode/QR generation uses `System.Drawing`, which is Windows-only (CA1416 warnings are expected; the app targets Windows hosting).
