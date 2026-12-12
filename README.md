# iPOS v2 — Modern Takeaway POS, Offline Android Kiosk, Storefront & Kitchen Display System

A cloud-native **and offline-first** modernization of the legacy VB.NET WinForms `MattKayDev/iPOS` desktop application into a unified **.NET 10 Blazor WebAssembly (PWA)** + **.NET 10 MAUI Blazor Hybrid (Android Tablet Kiosk)** + **Node.js (Express + TypeScript)** + **Supabase** + **Universal ESC/POS Thermal Printing** platform.

## Screenshots

### In-Store POS Terminal (`/pos`) & Half-and-Half Pizza / UK 14-Allergens Builder
| In-Store POS Till | Half-and-Half Pizza & UK 14-Allergens |
| :---: | :---: |
| ![In-Store POS Terminal](docs/screenshots/01-pos-terminal.png) | ![Half-and-Half Pizza & Allergen Warnings](docs/screenshots/02-half-and-half-allergens.png) |

### Kitchen Display System (`/kds`) & Walk-Up Self-Order Kiosk (`/kiosk`)
| Dark-Mode Kitchen Display (KDS) | 7-Inch Tablet Self-Order Kiosk & QR Table |
| :---: | :---: |
| ![Kitchen Display System](docs/screenshots/03-kds-board.png) | ![Walk-Up Self-Order Kiosk](docs/screenshots/04-self-order-kiosk.png) |

### Direct Customer Storefront (`/order`) & Multi-Restaurant Marketplace (`/marketplace`)
| Direct Takeaway Storefront | Local Multi-Restaurant Marketplace (UK FSA Ratings) |
| :---: | :---: |
| ![Customer Storefront](docs/screenshots/05-storefront.png) | ![Multi-Restaurant Marketplace](docs/screenshots/06-marketplace.png) |

### Admin Thermal Printer Setup (`/admin`) & Order Lookup / Partial Refunds (`/orders`)
| Touchscreen Thermal Printer Setup (58mm/80mm) | Order Lookup & Item-Level Partial Refunds |
| :---: | :---: |
| ![Admin Printers & Hardware](docs/screenshots/07-admin-printers.png) | ![Order Lookup & Partial Refunds](docs/screenshots/08-order-lookup-refunds.png) |

---

## Unified Experiences
- **`/pos` — In-Store POS Terminal:** Split-screen touch-optimized till for walk-in and phone orders, Caller ID customer lookup, UK postcode street lookup, Half-and-Half Pizza Builder, UK 14-Allergen badges, numeric keypad, and cash change calculator.
- **`/kds` — Kitchen Display System:** Full-screen dark-mode ticket board with All-Day Prep Summary Bar, Driver Dispatch assignment, Allergen warnings, Busy/Pause throttling, Web Audio chime alerts, and one-tap Undo.
- **`/orders` — Order Lookup & Partial Refunds:** Search past orders by Order `#`, phone, or name; issue item-level partial refunds, delivery-fee refunds, or full refunds with UK Hot (20%) vs. Cold Takeaway (0%) VAT Z-Report reconciliation.
- **`/kiosk` — Walk-Up Self-Order Kiosk & QR Table Ordering:** Full-screen attract screen, Eat-In/Takeaway selection, 60-second inactivity auto-reset, and `?table=N` QR ordering support.
- **`/order` & `/marketplace` — Direct Storefront & Multi-Restaurant Directory:** Mobile-first PWA with UK postcode delivery quotes (`postcodes.io`), UK FSA Food Hygiene Rating API badges, promo codes, loyalty points, Stripe Elements / Connect Express, and live order tracking.
- **`iPOS.Mobile` — Offline-First Android Tablet App (`.NET 10 MAUI Blazor Hybrid`):** Runs 100% offline on budget Android 7.0+ tablets with crash-safe **SQLite WAL**, direct **LAN TCP/9100 & Bluetooth SPP** ESC/POS printing, 24-hour store-and-forward sync, and Android Enterprise **LockTask** kiosk mode.
- **`iPOS.PrintAgent` — Local Hardware Bridge:** .NET 10 Worker Service that subscribes to Supabase Realtime `orders` and sends raw **ESC/POS** kitchen dockets and customer receipts to LAN/USB thermal printers.

---

## Repository Structure

```text
├── .github/workflows/deploy-hostinger.yml   # CI/CD: tests, publishes Blazor WASM into Node server/public
├── iPOS.sln                                 # .NET 10 Solution
├── supabase/
│   ├── migrations/
│   │   ├── 001_initial_schema.sql           # Tables, enums, indexes, Realtime publication
│   │   └── 002_rls_policies.sql             # Role-based Row-Level Security policies
│   └── seed.sql                             # Sample UK takeaway menu, modifiers, meal deals
├── src/
│   ├── iPOS.Shared/                         # Pure C# Models, DTOs, PricingCalculator, ModifierValidator
│   ├── iPOS.Client/                         # Blazor WASM + MudBlazor PWA
│   ├── iPOS.PrintAgent/                     # .NET 10 Worker Service for ESC/POS thermal printing
│   └── iPOS.WebhookServer/                  # Thin Node.js + Express + TypeScript API & static SPA host
└── tests/
    └── iPOS.Shared.Tests/                   # xUnit tests for pricing, modifiers, UK postcodes
```

---

## Quick Start (Local Demo Mode — Zero Setup)

By default, when Supabase and Stripe keys are left empty, **Demo Mode** is enabled automatically so you can run and test `/order`, `/pos`, `/kds`, and `/order/track/{id}` right away.

### 1. Run Unit Tests
```bash
dotnet test iPOS.sln
```

### 2. Run the Node.js API (`iPOS.WebhookServer`)
```bash
cd src/iPOS.WebhookServer
cp .env.example .env
npm install
npm run dev
```
The API runs on `http://localhost:3000` (`GET /api/health`, `POST /api/delivery/quote`, `POST /api/checkout/create-intent`, `POST /api/webhooks/stripe`).

### 3. Run the Blazor WASM App (`iPOS.Client`)
In a second terminal:
```bash
dotnet run --project src/iPOS.Client/iPOS.Client.csproj
```
Open the URL printed in the terminal (e.g., `http://localhost:5000`), and use `/login` to switch between Demo `Admin`, `Cashier`, `Kitchen`, and `Customer` roles.

### 4. Test Production Bundle Locally (Hostinger Mode)
```bash
dotnet publish src/iPOS.Client/iPOS.Client.csproj -c Release -o ./artifacts/client
rm -rf src/iPOS.WebhookServer/public && mkdir -p src/iPOS.WebhookServer/public
cp -R ./artifacts/client/wwwroot/. src/iPOS.WebhookServer/public/
cd src/iPOS.WebhookServer && npm run build && npm start
```
Then open `http://localhost:3000` — Express serves both `/api/*` and the compiled Blazor WASM SPA!

---

## Connecting Live Supabase & Stripe

1. **Supabase:**
   - Run `supabase/migrations/001_initial_schema.sql`, `supabase/migrations/002_rls_policies.sql`, and `supabase/seed.sql` in your Supabase SQL Editor (or via `supabase db push`).
   - Set `Supabase:Url` and `Supabase:AnonKey` in `src/iPOS.Client/wwwroot/appsettings.json`.
   - Set `SUPABASE_URL` and `SUPABASE_SERVICE_ROLE_KEY` in `src/iPOS.WebhookServer/.env` (never expose `service_role` in the Blazor client).
2. **Stripe:**
   - Set `Stripe:PublishableKey` in `src/iPOS.Client/wwwroot/appsettings.json`.
   - Set `STRIPE_SECRET_KEY`, `STRIPE_PUBLISHABLE_KEY`, and `STRIPE_WEBHOOK_SECRET` in `src/iPOS.WebhookServer/.env`.
   - Point your Stripe Webhook endpoint to `https://<your-domain>/api/webhooks/stripe` listening for `payment_intent.succeeded` and `charge.refunded`.
3. **Thermal Printer (`iPOS.PrintAgent`):**
   - Configure `Supabase:Url`, `Supabase:ServiceRoleKey`, and `Printer:Mode` (`Network` + `IpAddress`/`Port`, or `Console` for dry-run) in `src/iPOS.PrintAgent/appsettings.json`, then run:
     ```bash
     dotnet run --project src/iPOS.PrintAgent/iPOS.PrintAgent.csproj
     ```
