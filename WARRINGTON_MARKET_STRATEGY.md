# iPOS v2 — Warrington Go-To-Market, Pricing & Technical Backlog

## 1. Local Market Context (Warrington, UK)
- **Pricing Baseline:** Warrington takeaways follow standard UK supplier rates (Foodhub/Touch2Success, Epos Now, ChefSynk, ServeMate, ICRTouch), with local differentiation driven by on-site installation and Friday/Saturday evening support.
- **Typical Competitor Costs:**
  - **Self-Order Kiosk Hardware:** £150–£400 (BYO tablet + stand), £770–£1,200 (22"–24" commercial screen), £1,500–£2,600+ (floor-standing).
  - **Software Licensing:** £19–£59/month per kiosk; £35–£99/month base EPOS + web ordering.
  - **Foodhub Pain Points to Target:** 12-month lock-in contracts after trials, ~3.4% + 20p online card processing via Datman, platform control over marketplace customer data, and extra charges for kiosks/integrations.

---

## 2. Core Product Positioning (Sell Today vs. Future Add-On)
- **Lead Pitch (Ready Today):** Position iPOS v2 as an **All-in-One Offline-Resilient Takeaway POS (`/pos`), Kitchen Display (`/kds`), and Direct Commission-Free Web Storefront (`/r/{slug}`)** with built-in UK FSA Food Hygiene Rating display.
- **Key Differentiators:**
  1. **True Offline Resilience:** `.NET 10 MAUI` + local SQLite WAL + persistent ESC/POS print retry queue keeps counter orders and kitchen tickets running even if broadband fails.
  2. **Zero Hardware Lock-In:** Runs on a budget Android tablet + standard 58mm/80mm ESC/POS printer + existing Dojo/SumUp/Tyl/Square PDQ.
  3. **Lower Online Processing Fees:** Stripe Connect Express (~1.5% + 20p standard UK cards) saves takeaways ~1.9% per online order compared to Foodhub/Datman (~3.4% + 20p).
  4. **Self-Sufficient Cellular Option:** Pre-configured tablet on a kiosk stand with an M2M/IoT data SIM removes dependency on the takeaway's shop Wi-Fi.

---

## 3. Commercial & Pricing Model

### Monthly Hardware & Software Tiers
- **£50/month — All-In Managed Bundle:** Pre-configured Android tablet + kiosk stand + multi-network 4G/IoT data SIM + full POS/KDS/Storefront + in-person Warrington menu setup & Friday/Saturday evening support. *(Include a £50 refundable hardware deposit or 6-month minimum term to protect hardware outlay).*
- **£20/month — BYOD Software Only:** Runs on the takeaway's own tablet/screen and Wi-Fi. Includes explicit contract disclaimer excluding responsibility for third-party device performance, screen responsiveness, or touch-detection issues (minimum spec: Android 10+, 3GB+ RAM).

### Online Ordering Service Fee & UK Compliance
- **UK Legal Requirement (Payment Surcharges Regulations 2012/2018):** Charging consumers extra for paying by card/Apple Pay/Google Pay is illegal in the UK. Any fee MUST be structured and displayed as an **Online Ordering / Platform Service Fee** applied equally to **both card and cash** online orders (never applied to walk-in counter orders).
- **Recommended Fee Structure:**
  - Avoid a pure flat `3%` fee: on a £10–£15 order, `3%` (£0.30–£0.45) barely covers Stripe's `1.5% + 20p` (£0.35–£0.43), leaving near-zero margin or a loss on small baskets/non-UK cards.
  - Use **`3.5%` (minimum `50p`)** or **`2.5% + 20p`** customer-paid Online Service Fee at checkout (transparently displayed before payment), OR a flat **`50p` customer service fee** while the shop pays standard `1.5% + 20p` Stripe processing.
  - Note: For **Cash on Delivery/Collection** online orders, the shop collects the service fee in cash; deduct your share from their Stripe Connect payouts or monthly invoice.

---

## 4. SIM & Offline-First Architecture (24-Hour Heartbeat)
- **Constraint Reality Check:**
  - **In-Shop Counter POS / Walk-Up Kiosk Only:** Works purely offline with a **once-every-24-hours** store-and-forward sync (uses <50–100MB/month; viable on £0.70–£4.00/month UK multi-network M2M/IoT SIMs).
  - **Live Online Web Storefront (`/r/{slug}`):** Requires an active data connection during opening hours so web orders reach the kitchen immediately; a multi-network IoT SIM (EE/O2/Vodafone/Three) keeps this independent of the shop's broadband.
- **Implementation Spec (`.NET 10 MAUI` Android):**
  1. Persist `LastSuccessfulSyncUtc` in local SQLite.
  2. Trigger sync on app boot, `Connectivity.ConnectivityChanged`, and a periodic Android `WorkManager` task whenever `DateTime.UtcNow - LastSuccessfulSyncUtc >= TimeSpan.FromHours(24)`.
  3. Upload idempotent daily summary buckets keyed by `(TenantId, DeviceId, BusinessDate)` to prevent double-counting on retries.
  4. Return a signed **Ed25519 offline license lease** (valid 7–14 days) in the sync response so temporary mast outages never lock out a paying shop.
  5. Use Android Enterprise Device Owner policies to block OS/Google Play background updates over cellular data.

---

## 5. Missing Features & Prioritised Development Backlog

### Priority 1 — Must-Have Before First Warrington Live Demos
- [x] **Touchscreen Printer Setup & Test Print UI (`/admin`):** Wired up 58mm/80mm LAN (`/24` subnet scan) and Bluetooth SPP setup, Counter vs. Kitchen assignment, and 1-tap Test Print (`IPrinterSetupService` + Admin Printers tab).
- [x] **Half-and-Half Pizza Builder:** Left/right topping split selector with configurable pricing rule (`HighestHalf` or `AveragePrice`) in `HalfAndHalfCalculator` & `ModifierSelectorDialog`.
- [x] **UK 14-Allergen Badges & Ticket Warnings:** Official 14 UK allergens (`UkAllergens`) displayed before checkout in `ModifierSelectorDialog` & `/kiosk`, highlighted on `/kds` tickets, and bolded on ESC/POS thermal receipts.

### Priority 2 — Kiosk & Payment Expansion
- [x] **Customer-Facing Self-Order Kiosk Mode (`/kiosk`):** Dedicated walk-up screen (`SelfOrderKioskPage`) with idle attract screen, Eat-In/Takeaway selection, simplified touch layout, and 60s inactivity auto-reset timer.
- [x] **24-Hour Store-and-Forward Sync + Offline License Verification:** Implemented `StoreAndForwardSyncService` (`LastSuccessfulSyncUtc` overdue check + idempotent daily buckets) and `OfflineLicenseValidator` (7–14 day signed offline grace lease).
- [ ] **Integrated Card Reader Push (Optional):** `IPaymentTerminalService` abstraction & `StandaloneExternalTerminalService` ready; wire merchant credentials/SDK for Stripe Terminal, Dojo Cloud API, or Viva Wallet POS when onboarded.

### Priority 3 — Scale & Additional Takeaway Workflows
- [x] **Caller ID & Driver Dispatch Module:** Offline-capable UK phone normalization & returning-customer address/history lookup (`CallerIdLookupService`) in `/pos`, plus 1-tap Driver Run assignment on `/kds` delivery tickets and receipts.
- [x] **UK Hot vs. Cold Takeaway VAT Split:** 20% standard VAT (hot food + eat-in table orders) vs. 0% zero-rated VAT (cold takeaway items) calculated in `SalesReportCalculator` and displayed on `/admin` Z-Reports.
- [x] **QR Table Ordering:** `?table=N` query flow supported on both `/order` and `/kiosk`, shown on KDS tickets and kitchen receipts, and automatically treated as 20% HMRC Eat-In VAT.
