# iPOS v2 — Product & Competitor Comparison Summary

> **Status:** Built & verified across Web PWA (`.NET 10 Blazor WASM`), Offline Android Tablet Kiosk (`.NET 10 MAUI Blazor Hybrid`), Local SQLite WAL Engine, Universal ESC/POS Thermal Printing Hub, Node.js/Express API, and Supabase Cloud.

---

## 1. Core Product & Scope

### Kiosk-Only or Multi-Channel?
**Multi-channel by architecture, switchable to a standalone offline kiosk via a single config flag (`DeploymentProfile`).**

- **Built today:**
  - **In-Store Staff POS Till (`/pos`):** Split-screen touch till for walk-in & phone orders, UK postcode street lookup, inline delivery fee overrides, cash change calculator, and recent orders drawer.
  - **Kitchen Display System (`/kds`):** Dark-mode live ticket board with All-Day Prep Summary Bar, status filters, Busy Mode (+15/+30 mins) & Pause New Orders toggles, audio chime alerts, and one-tap Undo.
  - **Order Lookup & Partial/Full Refunds (`/orders`):** Search past orders over the phone by Order `#`, phone number, or customer name; issue item-level partial refunds, delivery-fee refunds, or full refunds with Z-Report reconciliation.
  - **Admin Control Panel (`/admin`):** Self-service store & delivery settings, full Menu & Modifier CRUD, promo codes, loyalty points, opening hours, Busy Mode, Z-Report, and SMS logs.
  - **Branded Direct Web Ordering Storefront (`/order` & `/r/{slug}`):** Mobile-first PWA with UK postcode delivery quotes, free-delivery progress bar, promo codes, loyalty points, customer reviews, and live order tracking (`/order/track/{id}`).
  - **Multi-Restaurant Marketplace (`/marketplace` & `/platform`):** Just Eat / Foodhub-style local takeaway directory with UK FSA Food Hygiene Rating API integration and Stripe Connect Express payouts.
  - **Standalone Offline Kiosk Profile (`KioskOffline`):** Hides Marketplace, Online Storefront, Customer Self-Order Kiosk, and Platform Admin so standalone takeaways see only **POS Till + Order History + Admin + optional local KDS**.
- **Not built yet (honest gaps):**
  - **Customer-facing in-shop self-order kiosk UI** (walk-up attract screen + auto-reset checkout) is currently disabled/not built, though it can be adapted from `/order`.
  - **QR table ordering** (dine-in table numbers) is not built (focused on takeaway walk-in, collection, and delivery).

### Target Takeaway Style (Pizza / Kebab / Chippy Complexity)
- **Built today:**
  - Required & optional **modifier groups** with min/max selection rules and per-option price deltas (pizza sizes, crusts, sauces, salad, extra toppings), with pinned top validation highlighting exact missed required groups.
  - **Meal deals** (e.g., *"Any 2× 12" Pizzas + Garlic Bread + Bottle of Drink"*) can be configured as a deal item with chained required modifier groups.
- **Not built yet (high-value additions for pizza/kebab shops & chippies):**
  - **Half-and-half pizzas** (left/right topping split with highest-half pricing).
  - **Dedicated UK 14-allergen badges / Natasha's Law warnings** (currently free-text item descriptions only).

---

## 2. Hardware & Peripheral Compatibility

### Operating System
- **Any modern browser / PWA (`iPOS.Client`):** Runs on Windows touchscreens, iPads, Android tablets, Macs, and Chromebooks.
- **Native Offline Android App (`iPOS.Mobile` — `.NET 10 MAUI Blazor Hybrid`):** Runs natively on **Android 7.0+ (API 24+)** tablets (including budget £50–£80 Amazon Android tablets, TCL, Lenovo, and Sunmi terminals) with crash-safe local **SQLite WAL** storage and free (£0/month) Android Enterprise **LockTask** kiosk mode.
- **Raspberry Pi / Linux:** Core SQLite & ESC/POS libraries are `.NET 10` cross-platform and ready; a dedicated Pi appliance wrapper is planned next.

### Receipt & Kitchen Printing
- **Direct ESC/POS printing — no proprietary cloud print bridge required:**
  - Built-in `iPOS.Printing` hub generates standard **58mm (32-col) and 80mm (48-col)** ESC/POS receipts, cash drawer kick pulses, auto-cut commands, and test pages.
  - Backed by a **persistent SQLite print retry queue** so receipts survive paper-out or bumped cables without losing orders.
  - Transports built: **LAN / Wi-Fi TCP port 9100** (with automatic parallel `/24` subnet printer discovery), **Android Bluetooth SPP** (any paired generic/Sunmi/Star/Rongta/Xprinter/Munbyn), **Linux USB raw (`/dev/usb/lp0`)**, plus an optional cloud-connected `.NET 10 PrintAgent` (`iPOS.PrintAgent`) for remote online orders.
  - *Pending small wire-up:* Touchscreen Printer Setup & Test Print tab inside `/admin`.

### Payment Terminal Integration
- **Online web orders:** Integrated with **Stripe Elements + Stripe Connect Express** (Card, Apple Pay, Google Pay).
- **In-shop POS / counter:** Currently **card-reader agnostic** — Cash + "Card" button alongside any existing Dojo, SumUp, Square, Tyl, Viva Wallet, or Worldpay terminal (zero extra terminal fees).
- **Direct integrated card reader push** (Stripe Terminal / Tap to Pay on Android, Dojo Cloud API, or Viva Wallet POS API) is **not integrated yet**, though straightforward to add later.

---

## 3. Integration vs. Standalone

### Existing Till / EPOS Sync
- **Standalone unit:** Prints straight to the shop's 58mm/80mm kitchen/counter thermal printer and/or displays on the built-in KDS alongside any existing till.
- Does **not** currently push orders into third-party EPOS systems (Foodhub/Touch2Success, Epos Now, Square), though the Express/TypeScript API layer (`iPOS.WebhookServer`) can support outbound webhooks or bridges if needed later.

### Menu Management (Busy Saturday Night Test)
- **Fast & self-service inside `/admin` (Admin role only):**
  - Changing a price or toggling an item **Out of Stock / Unavailable** takes ~2 taps and updates POS, KDS, and Storefront immediately.
  - Modifiers, toppings, delivery fees, minimum order values, and opening hours are all editable in-app without calling support.
  - **Busy Mode (+15/+30 mins) and Pause New Orders** are 1-tap toggles directly on the KDS header.

---

## 4. Business Model & Support

### Pricing Structure (Supported by the Platform)
The architecture supports **all three commercial models**:
1. **Flat Monthly SaaS / Tablet-as-a-Service:** e.g., £39–£99/month (optionally bundled with an Android tablet + data SIM), enforceable via Android Enterprise Device Owner + planned Ed25519 license heartbeat (£0/month MDM cost).
2. **Customer-Paid Service Fee (£0-to-Shop Model):** Easy to add a 30p–50p customer service fee at online checkout via the pricing calculator and Stripe Connect application fee.
3. **Commission / Payment Revenue Share:** **Stripe Connect Express** destination charges + configurable `CommissionRate` per restaurant are already implemented in `iPOS.WebhookServer` and `/platform`.

### Local Advantage (Warrington)
Because iPOS runs **100% offline on a budget Android tablet + any standard 80mm thermal printer** with £0/month MDM overhead, you can offer:
- In-person menu setup and on-site installation with the shop's existing printer in minutes.
- Direct local Friday/Saturday evening support (WhatsApp / phone / on-site) instead of national call centres.

---

## Top 3 Gaps to Close Before Local Takeaway Demos
1. **Half-and-Half Pizza + UK 14-Allergen Tags** (high impact for Warrington pizza/kebab shops & chippies).
2. **Touchscreen Printer Setup & Test Print UI in `/admin`** (for live 58mm/80mm printing demos on the 7" TCL tablet).
3. **Optional Integrated Card Reader** (e.g., Stripe Tap to Pay on Android or Dojo API) for shops that want automatic amount push to the terminal.
