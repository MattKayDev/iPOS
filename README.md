# iPOS v2 — Modern Takeaway POS, Storefront & Kitchen Display System

A cloud-native modernization of the legacy VB.NET WinForms `MattKayDev/iPOS` desktop application into a unified **.NET 10 Blazor WebAssembly (PWA)** + **Node.js (Express + TypeScript)** + **Supabase** platform designed for **Hostinger Business Web Hosting**.

## Unified Experiences
- **`/order` — Customer Storefront (PWA):** Mobile-first menu with category tabs, allergen badges, dynamic modifier selection (`min_selections` / `max_selections`), UK postcode delivery radius & tiered fee quotes (`postcodes.io`), Stripe Elements (Apple Pay / Google Pay / Card), and live order tracking at `/order/track/{orderId}`.
- **`/pos` — In-Store POS Terminal:** Split-screen touch-optimized till for walk-in and phone orders, customer phone lookup, touch numeric keypad, and UK cash change calculator.
- **`/kds` — Kitchen Display System:** Full-screen dark-mode ticket board with Supabase Realtime updates, Web Audio API chime alerts, wait-time urgency color coding, and one-tap status progression (`Pending` -> `Preparing` -> `Ready` -> `Out for Delivery` -> `Completed`).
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
