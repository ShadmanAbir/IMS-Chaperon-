# IMS — Chaperon Inventory Management System

A full-featured Inventory Management System built for a sack-based trading business (rice/grain style commodities sold in 25 kg / 50 kg sacks, tons, and loose KG). Designed and maintained by a solo developer with a focus on simple architecture, low file count, and minimal user hassle.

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

- Unit conversions (KG, 25 kg sack, 50 kg sack, Ton) are seeded automatically at startup.
- Demo/business data can be seeded by visiting `GET /seed` while the app is running (development helper).

## Project Structure

```
Controllers/    MVC controllers (one per business area + BaseController)
Models/         EF Core entities (Product, Inventory, Transactions, LooseSack, ...)
ViewModels/     Screen-facing models
Services/       Business logic (GenericService, TransactionService, InventoryService, ...)
Data/           ApplicationDbContext + DatabaseSeeder
Migrations/     EF Core migrations (single squashed InitialCreate)
SeedData/       Unit conversion seed
Views/          Razor views (Bootstrap 5 themed)
wwwroot/        Static assets + generated product images/barcodes/QR codes
```

## Feature Roadmap & Status

### ✅ Completed

| Feature | Notes |
|---|---|
| Master data CRUD | Customers, Vendors, Warehouses, Products |
| Authentication | Identity login, auto-created admin, register button removed |
| Purchase workflow | Multi-item purchases, per-item warehouse, other costs & discount |
| Sale workflow | Multi-item sales, unit selection (sack/KG/ton), lot numbers |
| Inventory tracking | Per product / per warehouse quantities (KG, sacks, tons) |
| Loose sack handling | Open a sack, sell by KG, track remaining quantity |
| Inventory adjustments | Damaged sack write-off, move remainder to loose sack, stock corrections |
| Searchable dropdowns | Customers/vendors by name or phone, products by name, with debounce |
| Price management | Purchase price history + admin-set suggested (market) price with 1.2× fallback |
| Customer/Vendor ledger | Transaction history, due / advance / balance on details pages |
| Due & advance at POS | Live balance + due shown while creating purchases and sales |
| Barcode & QR | Generated per product, printable barcode page |
| Basic receipt | Simple HTML receipt (placeholder until the real receipt is sampled) |
| Dashboards | Real-data dashboard with stats cards and Chart.js charts |
| Responsive UI | Professional Bootstrap 5 theme, mobile/tablet friendly |

### 🚧 Planned / In Progress

| Feature | Status | Notes |
|---|---|---|
| Warehouse capacity model | Deferred | Capacity stored as a simple unit until sack-based capacity rules are decided |
| Automatic warehouse recommendation | Planned | Currently manual warehouse selection only |
| Final receipt design | Waiting on input | Will be rebuilt from the client's actual paper receipt |
| Roles & permissions | Planned | Single admin user for now |
| Payment collection module | Planned | Standalone due-payment entry outside purchase/sale |
| Reports & export | Planned | Date-range sales/purchase/stock reports, PDF/Excel export |
| AutoMapper upgrade | Planned | v12.0.1 has a known advisory (NU1903); upgrade pending license review |
| Nullable-warning cleanup | Planned | ~25 non-blocking compiler warnings to be addressed |

## Development Notes

- Migrations were squashed into a single `InitialCreate` (2026-02) — for a fresh database just run `dotnet ef database update`.
- Barcode/QR generation uses `System.Drawing`, which is Windows-only (CA1416 warnings are expected; the app targets Windows hosting).
