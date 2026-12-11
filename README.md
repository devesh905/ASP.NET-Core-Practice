# OrderHub

OrderHub is an ASP.NET Core 8 Web API for managing an e-commerce product catalog, customers, and order fulfillment with stock tracking.

## Tech Stack

- **.NET 8** (ASP.NET Core Web API with Controllers)
- **Entity Framework Core 8** + **SQL Server (LocalDB)**
- **Swagger / OpenAPI** (`Swashbuckle.AspNetCore`)

## Project Structure

```text
OrderHub/
├── Controllers/       # REST API endpoints (Categories, Products, Customers, Orders)
├── Data/              # EF Core DbContext and startup database initializer/seeder
├── Middleware/        # Custom request pipeline middleware
├── Models/            # Entities, Configuration POCOs, DTOs, and Domain Exceptions
├── Services/          # Business logic services and interfaces
├── appsettings.json   # Connection strings, OrderSettings, and Authentication settings
└── Program.cs         # DI container and HTTP request pipeline setup
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer SDK with compatible runtime)
- **SQL Server LocalDB** (`(localdb)\mssqllocaldb`) — included with Visual Studio or installable via SQL Server Express LocalDB.
  - If you are using a different SQL Server instance or Docker container, update `ConnectionStrings:DefaultConnection` in `OrderHub/appsettings.json`.

## Running the Application

1. Restore dependencies and build:
   ```bash
   dotnet restore
   dotnet build
   ```

2. Run the API:
   ```bash
   dotnet run --project OrderHub
   ```

3. Open Swagger UI in your browser:
   - HTTP: `http://localhost:5280/swagger`
   - HTTPS: `https://localhost:7280/swagger`

On startup, `DbInitializer` ensures the database schema is created (`EnsureCreated`) and populates initial seed data if the database is empty.

## Authentication

Protected endpoints require the `X-Api-Key` HTTP header. The local development key configured in `OrderHub/appsettings.json` is:

```text
X-Api-Key: orderhub-dev-key-2026
```

In Swagger UI, click **Authorize** and enter `orderhub-dev-key-2026`.

## Seed Data Summary

When initialized for the first time, the database is seeded with:

- **4 Categories**: `Electronics`, `Peripherals`, `Office Furniture`, `Accessories`
- **8 Products**:
  - `ELC-MON-27` — 27-Inch 4K IPS Monitor ($429.99, stock: 18)
  - `ELC-HDP-01` — Wireless Noise-Cancelling Headphones ($199.50, stock: 3)
  - `PER-KBD-75` — Mechanical Keyboard 75% ($129.00, stock: 25)
  - `PER-MOU-MX` — Ergonomic Wireless Mouse ($69.99, stock: 40)
  - `PER-DCK-TB4` — Thunderbolt 4 Docking Station ($249.00, stock: 2)
  - `FUR-CHR-02` — Mesh Ergonomic Task Chair ($349.00, stock: 10)
  - `ACC-STD-AL` — Aluminum Laptop Stand ($39.99, stock: 50)
  - `ACC-CBL-USBC` — Braided USB-C 100W Cable (2m) ($18.50, stock: 4)
- **3 Customers**:
  - `Alice Johnson` (`alice.johnson@example.com`)
  - `Marcus Chen` (`marcus.chen@example.com`)
  - `Priya Nair` (`priya.nair@example.com`)
- **2 Sample Orders**:
  - `ORD-20261125-0001` (Alice Johnson, Delivered)
  - `ORD-20261128-0002` (Marcus Chen, Confirmed)

## Promotions & Order Rules

- Promo codes: `SAVE10` (10% off), `VIP20` (20% off)
- Bulk order discount (when no promo code is used and total units >= 5): 5% off
- Order settings in `appsettings.json`: 8% tax (`TaxRate: 0.08`), `$9.99` shipping (`ShippingFee: 9.99`), free shipping on orders >= `$100.00` (`FreeShippingThreshold: 100.00`).
