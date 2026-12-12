-- ============================================================================
-- iPOS v2 — Migration 008: Warrington Features Schema Sync & Security Hardening
-- ============================================================================

-- 1. Menu Items: UK Hot/Cold VAT & Half-and-Half Pizza support
alter table public.menu_items
  add column if not exists is_zero_rated_vat boolean not null default false,
  add column if not exists allow_half_and_half boolean not null default false;

-- 2. Orders: QR Table Ordering & Driver Dispatch
alter table public.orders
  add column if not exists table_number text,
  add column if not exists driver_name text;

-- 3. Order Items: UK 14-Allergens Snapshot & Hot/Cold VAT Snapshot
alter table public.order_items
  add column if not exists allergens_snapshot text[] not null default '{}',
  add column if not exists is_zero_rated_vat boolean not null default false;

-- 4. Store Settings: Max Delivery Radius, Half-and-Half Rule & UK-Compliant Online Service Fee
alter table public.store_settings
  add column if not exists max_delivery_miles numeric(5,2) not null default 5.00,
  add column if not exists half_and_half_rule text not null default 'highest_half',
  add column if not exists enable_online_service_fee boolean not null default false,
  add column if not exists online_service_fee_percent numeric(5,2) not null default 3.50,
  add column if not exists online_service_fee_min numeric(6,2) not null default 0.50;

-- 5. Enable Half-and-Half on existing seeded Pizza items
update public.menu_items
set allow_half_and_half = true
where category_id in (select id from public.categories where lower(name) like '%pizza%');

-- 6. Revoke PUBLIC/anon/authenticated RPC execution on internal trigger functions
revoke all on function public.handle_new_user() from public, anon, authenticated;

do $$
begin
  if exists (
    select 1 from pg_proc p
    join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'public' and p.proname = 'rls_auto_enable'
  ) then
    execute 'revoke all on function public.rls_auto_enable() from public, anon, authenticated';
  end if;
end $$;
