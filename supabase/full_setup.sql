-- =============================================================================
-- iPOS v2 - Combined Full Supabase Setup Script (Migrations 001-006 + Seed)
-- Paste this entire file into the Supabase SQL Editor and click Run.
-- =============================================================================

-- >>> BEGIN supabase/migrations/001_initial_schema.sql
-- =============================================================================
-- iPOS v2 - Initial Database Schema
-- Migration: 001_initial_schema.sql
-- Target: Supabase (PostgreSQL 15+)
-- =============================================================================

-- Enable required extensions
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- -----------------------------------------------------------------------------
-- 1. Custom Enum Types
-- -----------------------------------------------------------------------------
CREATE TYPE public.user_role AS ENUM (
    'customer',
    'cashier',
    'kitchen',
    'admin'
);

CREATE TYPE public.order_source AS ENUM (
    'pos_walkin',
    'pos_phone',
    'web_storefront'
);

CREATE TYPE public.fulfillment_type AS ENUM (
    'collection',
    'delivery'
);

CREATE TYPE public.order_status AS ENUM (
    'awaiting_payment',
    'pending',
    'preparing',
    'ready',
    'out_for_delivery',
    'completed',
    'cancelled'
);

CREATE TYPE public.payment_method AS ENUM (
    'cash',
    'card_terminal',
    'stripe_online'
);

CREATE TYPE public.payment_status AS ENUM (
    'unpaid',
    'paid',
    'refunded'
);

-- -----------------------------------------------------------------------------
-- 2. Tables
-- -----------------------------------------------------------------------------

-- Profiles (extends Supabase auth.users)
CREATE TABLE public.profiles (
    id UUID PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
    full_name TEXT,
    phone TEXT,
    role public.user_role NOT NULL DEFAULT 'customer',
    default_postcode TEXT,
    default_address TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_profiles_phone ON public.profiles(phone);
CREATE INDEX idx_profiles_role ON public.profiles(role);

-- Automatically create a profile row when a new auth user signs up
CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
BEGIN
    INSERT INTO public.profiles (id, full_name, phone, role)
    VALUES (
        NEW.id,
        COALESCE(NEW.raw_user_meta_data->>'full_name', ''),
        COALESCE(NEW.raw_user_meta_data->>'phone', ''),
        'customer'
    );
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS on_auth_user_created ON auth.users;
CREATE TRIGGER on_auth_user_created
    AFTER INSERT ON auth.users
    FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

-- Menu Categories
CREATE TABLE public.categories (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name TEXT NOT NULL,
    description TEXT,
    sort_order INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_categories_active_sort ON public.categories(is_active, sort_order);

-- Menu Items
CREATE TABLE public.menu_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id UUID NOT NULL REFERENCES public.categories(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    description TEXT,
    base_price NUMERIC(10, 2) NOT NULL CHECK (base_price >= 0),
    image_url TEXT,
    allergens TEXT[] NOT NULL DEFAULT '{}',
    is_available BOOLEAN NOT NULL DEFAULT TRUE,
    sort_order INT NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_menu_items_category ON public.menu_items(category_id, sort_order);
CREATE INDEX idx_menu_items_available ON public.menu_items(is_available);

-- Modifier Groups (e.g., Pizza Size, Crust, Toppings, Kebab Salad/Sauce, Meal Upgrade)
CREATE TABLE public.modifier_groups (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name TEXT NOT NULL,
    min_selections INT NOT NULL DEFAULT 0 CHECK (min_selections >= 0),
    max_selections INT NOT NULL DEFAULT 1 CHECK (max_selections >= 1),
    CONSTRAINT chk_modifier_selection_bounds CHECK (max_selections >= min_selections)
);

-- Modifier Options
CREATE TABLE public.modifier_options (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    group_id UUID NOT NULL REFERENCES public.modifier_groups(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    price_delta NUMERIC(10, 2) NOT NULL DEFAULT 0.00,
    sort_order INT NOT NULL DEFAULT 0
);

CREATE INDEX idx_modifier_options_group ON public.modifier_options(group_id, sort_order);

-- Join Table: Menu Items <-> Modifier Groups
CREATE TABLE public.item_modifier_groups (
    menu_item_id UUID NOT NULL REFERENCES public.menu_items(id) ON DELETE CASCADE,
    modifier_group_id UUID NOT NULL REFERENCES public.modifier_groups(id) ON DELETE CASCADE,
    sort_order INT NOT NULL DEFAULT 0,
    PRIMARY KEY (menu_item_id, modifier_group_id)
);

CREATE INDEX idx_item_modifier_groups_item ON public.item_modifier_groups(menu_item_id, sort_order);

-- Orders
CREATE TABLE public.orders (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_number SERIAL UNIQUE NOT NULL,
    customer_id UUID REFERENCES public.profiles(id) ON DELETE SET NULL,
    source public.order_source NOT NULL DEFAULT 'web_storefront',
    fulfillment_type public.fulfillment_type NOT NULL DEFAULT 'collection',
    status public.order_status NOT NULL DEFAULT 'awaiting_payment',
    payment_method public.payment_method NOT NULL DEFAULT 'stripe_online',
    payment_status public.payment_status NOT NULL DEFAULT 'unpaid',
    stripe_payment_intent_id TEXT,
    customer_name TEXT,
    customer_phone TEXT,
    delivery_address TEXT,
    delivery_postcode TEXT,
    subtotal NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (subtotal >= 0),
    delivery_fee NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (delivery_fee >= 0),
    discount_amount NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (discount_amount >= 0),
    total NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (total >= 0),
    notes TEXT,
    printed BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_orders_status_created ON public.orders(status, created_at DESC);
CREATE INDEX idx_orders_customer_id ON public.orders(customer_id);
CREATE INDEX idx_orders_customer_phone ON public.orders(customer_phone);
CREATE INDEX idx_orders_stripe_pi ON public.orders(stripe_payment_intent_id) WHERE stripe_payment_intent_id IS NOT NULL;
CREATE INDEX idx_orders_unprinted ON public.orders(printed, status) WHERE printed = FALSE;

-- Order Items (immutable snapshot at time of order)
CREATE TABLE public.order_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES public.orders(id) ON DELETE CASCADE,
    menu_item_id UUID REFERENCES public.menu_items(id) ON DELETE SET NULL,
    item_name_snapshot TEXT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC(10, 2) NOT NULL CHECK (unit_price >= 0),
    selected_modifiers JSONB NOT NULL DEFAULT '[]'::jsonb,
    line_total NUMERIC(10, 2) NOT NULL CHECK (line_total >= 0)
);

CREATE INDEX idx_order_items_order_id ON public.order_items(order_id);

-- Updated-at trigger helper
CREATE OR REPLACE FUNCTION public.set_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_profiles_updated_at
    BEFORE UPDATE ON public.profiles
    FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

CREATE TRIGGER trg_orders_updated_at
    BEFORE UPDATE ON public.orders
    FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- -----------------------------------------------------------------------------
-- 3. Enable Supabase Realtime on orders (Task A3)
-- -----------------------------------------------------------------------------
ALTER TABLE public.orders REPLICA IDENTITY FULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_publication_tables
        WHERE pubname = 'supabase_realtime'
          AND schemaname = 'public'
          AND tablename = 'orders'
    ) THEN
        ALTER PUBLICATION supabase_realtime ADD TABLE public.orders;
    END IF;
END $$;

-- Storage bucket for menu photography (idempotent)
INSERT INTO storage.buckets (id, name, public)
VALUES ('menu-images', 'menu-images', TRUE)
ON CONFLICT (id) DO NOTHING;

-- <<< END supabase/migrations/001_initial_schema.sql

-- >>> BEGIN supabase/migrations/002_rls_policies.sql
-- =============================================================================
-- iPOS v2 - Row-Level Security (RLS) Policies
-- Migration: 002_rls_policies.sql
-- =============================================================================

-- Helper function: check if current authenticated user is staff
CREATE OR REPLACE FUNCTION public.is_staff()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT EXISTS (
        SELECT 1
        FROM public.profiles
        WHERE id = auth.uid()
          AND role IN ('cashier', 'kitchen', 'admin')
    );
$$;

-- Helper function: check if current authenticated user is admin
CREATE OR REPLACE FUNCTION public.is_admin()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT EXISTS (
        SELECT 1
        FROM public.profiles
        WHERE id = auth.uid()
          AND role = 'admin'
    );
$$;

-- -----------------------------------------------------------------------------
-- Enable RLS on all tables
-- -----------------------------------------------------------------------------
ALTER TABLE public.profiles ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.categories ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.menu_items ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.modifier_groups ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.modifier_options ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.item_modifier_groups ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.orders ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.order_items ENABLE ROW LEVEL SECURITY;

-- -----------------------------------------------------------------------------
-- 1. profiles
-- -----------------------------------------------------------------------------
CREATE POLICY "Users can view own profile"
    ON public.profiles FOR SELECT
    USING (auth.uid() = id OR public.is_staff());

CREATE POLICY "Users can update own profile (excluding role)"
    ON public.profiles FOR UPDATE
    USING (auth.uid() = id)
    WITH CHECK (
        auth.uid() = id
        AND role = (SELECT p.role FROM public.profiles p WHERE p.id = auth.uid())
    );

CREATE POLICY "Admins have full access to profiles"
    ON public.profiles FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

-- -----------------------------------------------------------------------------
-- 2. Menu Catalogue (categories, menu_items, modifier_groups, modifier_options, item_modifier_groups)
--    Public (anon + authenticated) can SELECT active/available items.
--    Admins can manage all catalogue records.
-- -----------------------------------------------------------------------------
CREATE POLICY "Public can read active categories"
    ON public.categories FOR SELECT
    USING (is_active = TRUE OR public.is_staff());

CREATE POLICY "Admins can manage categories"
    ON public.categories FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

CREATE POLICY "Public can read available menu items"
    ON public.menu_items FOR SELECT
    USING (is_available = TRUE OR public.is_staff());

CREATE POLICY "Admins can manage menu items"
    ON public.menu_items FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

CREATE POLICY "Public can read modifier groups"
    ON public.modifier_groups FOR SELECT
    USING (TRUE);

CREATE POLICY "Admins can manage modifier groups"
    ON public.modifier_groups FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

CREATE POLICY "Public can read modifier options"
    ON public.modifier_options FOR SELECT
    USING (TRUE);

CREATE POLICY "Admins can manage modifier options"
    ON public.modifier_options FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

CREATE POLICY "Public can read item modifier links"
    ON public.item_modifier_groups FOR SELECT
    USING (TRUE);

CREATE POLICY "Admins can manage item modifier links"
    ON public.item_modifier_groups FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

-- -----------------------------------------------------------------------------
-- 3. orders
--    - Anyone can INSERT a web order in 'awaiting_payment' status.
--    - Staff (cashier/kitchen/admin) can INSERT orders in 'pending' (or any valid) status.
--    - Customers can SELECT their own orders (by customer_id) or track an order by its UUID.
--    - Staff have full SELECT and UPDATE access to all orders.
-- -----------------------------------------------------------------------------
CREATE POLICY "Public can create awaiting_payment orders"
    ON public.orders FOR INSERT
    WITH CHECK (
        status = 'awaiting_payment'
        AND payment_status = 'unpaid'
    );

CREATE POLICY "Staff can create orders"
    ON public.orders FOR INSERT
    WITH CHECK (public.is_staff());

CREATE POLICY "Customers can view own orders or track by UUID"
    ON public.orders FOR SELECT
    USING (
        public.is_staff()
        OR (auth.uid() IS NOT NULL AND customer_id = auth.uid())
        -- Allow guest storefront order tracking when queried directly by order UUID
        OR (auth.uid() IS NULL AND id IS NOT NULL)
    );

CREATE POLICY "Staff can update orders"
    ON public.orders FOR UPDATE
    USING (public.is_staff())
    WITH CHECK (public.is_staff());

CREATE POLICY "Admins can delete orders"
    ON public.orders FOR DELETE
    USING (public.is_admin());

-- -----------------------------------------------------------------------------
-- 4. order_items
-- -----------------------------------------------------------------------------
CREATE POLICY "Anyone can insert order items for awaiting_payment orders"
    ON public.order_items FOR INSERT
    WITH CHECK (
        public.is_staff()
        OR EXISTS (
            SELECT 1
            FROM public.orders o
            WHERE o.id = order_id
              AND o.status = 'awaiting_payment'
        )
    );

CREATE POLICY "View order items if parent order is visible"
    ON public.order_items FOR SELECT
    USING (
        public.is_staff()
        OR EXISTS (
            SELECT 1
            FROM public.orders o
            WHERE o.id = order_id
              AND (
                  (auth.uid() IS NOT NULL AND o.customer_id = auth.uid())
                  OR auth.uid() IS NULL
              )
        )
    );

CREATE POLICY "Staff can update order items"
    ON public.order_items FOR UPDATE
    USING (public.is_staff())
    WITH CHECK (public.is_staff());

CREATE POLICY "Admins can delete order items"
    ON public.order_items FOR DELETE
    USING (public.is_admin());

-- -----------------------------------------------------------------------------
-- 5. Storage bucket policies (menu-images)
-- -----------------------------------------------------------------------------
CREATE POLICY "Public can view menu images"
    ON storage.objects FOR SELECT
    USING (bucket_id = 'menu-images');

CREATE POLICY "Admins can upload menu images"
    ON storage.objects FOR INSERT
    WITH CHECK (bucket_id = 'menu-images' AND public.is_admin());

CREATE POLICY "Admins can update menu images"
    ON storage.objects FOR UPDATE
    USING (bucket_id = 'menu-images' AND public.is_admin());

CREATE POLICY "Admins can delete menu images"
    ON storage.objects FOR DELETE
    USING (bucket_id = 'menu-images' AND public.is_admin());

-- <<< END supabase/migrations/002_rls_policies.sql

-- >>> BEGIN supabase/migrations/003_store_settings.sql
-- =============================================================================
-- iPOS v2 - Store Settings Table & Admin-Only RLS Policies
-- Migration: 003_store_settings.sql
-- =============================================================================

CREATE TABLE IF NOT EXISTS public.store_settings (
    id INT PRIMARY KEY DEFAULT 1 CHECK (id = 1),
    store_name TEXT NOT NULL DEFAULT 'iPOS Takeaway',
    address_line1 TEXT NOT NULL DEFAULT '1 High Street',
    city TEXT NOT NULL DEFAULT 'London',
    postcode TEXT NOT NULL DEFAULT 'SW1A 1AA',
    phone TEXT NOT NULL DEFAULT '020 7946 0000',
    currency_symbol TEXT NOT NULL DEFAULT '£',
    vat_rate NUMERIC(5, 4) NOT NULL DEFAULT 0.2000 CHECK (vat_rate >= 0 AND vat_rate <= 1),
    default_delivery_fee NUMERIC(10, 2) NOT NULL DEFAULT 2.00 CHECK (default_delivery_fee >= 0),
    free_delivery_over NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (free_delivery_over >= 0),
    minimum_delivery_order NUMERIC(10, 2) NOT NULL DEFAULT 10.00 CHECK (minimum_delivery_order >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

INSERT INTO public.store_settings (id) VALUES (1) ON CONFLICT (id) DO NOTHING;

CREATE TRIGGER trg_store_settings_updated_at
    BEFORE UPDATE ON public.store_settings
    FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

ALTER TABLE public.store_settings ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Public can read store settings"
    ON public.store_settings FOR SELECT
    USING (TRUE);

CREATE POLICY "Admins can manage store settings"
    ON public.store_settings FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

-- <<< END supabase/migrations/003_store_settings.sql

-- >>> BEGIN supabase/migrations/004_promos_loyalty_hours.sql
-- =============================================================================
-- iPOS v2 - Promo Codes, Loyalty Points, Opening Hours, Busy Mode & Notification Log
-- Migration: 004_promos_loyalty_hours.sql
-- =============================================================================

-- 1. Promo / Discount Codes
CREATE TYPE public.discount_type AS ENUM ('percentage', 'fixed');

CREATE TABLE IF NOT EXISTS public.promo_codes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL UNIQUE,
    description TEXT,
    discount_type public.discount_type NOT NULL DEFAULT 'percentage',
    discount_value NUMERIC(10, 2) NOT NULL CHECK (discount_value > 0),
    min_order_amount NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (min_order_amount >= 0),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    expires_at TIMESTAMPTZ,
    usage_count INT NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_promo_codes_code ON public.promo_codes(UPPER(code));

-- Seed default promotional codes to convert aggregator customers to direct ordering
INSERT INTO public.promo_codes (code, description, discount_type, discount_value, min_order_amount, is_active) VALUES
    ('WELCOME10', '10% off your direct order',         'percentage', 10.00, 10.00, TRUE),
    ('DIRECT5',   '£5 off orders over £25',            'fixed',       5.00, 25.00, TRUE)
ON CONFLICT (code) DO NOTHING;

-- 2. Customer Loyalty Points (keyed by phone number so walk-in, phone & guest web orders earn points)
CREATE TABLE IF NOT EXISTS public.loyalty_accounts (
    phone TEXT PRIMARY KEY,
    customer_name TEXT,
    points INT NOT NULL DEFAULT 0 CHECK (points >= 0),
    lifetime_points INT NOT NULL DEFAULT 0,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 3. Extend store_settings with Busy Mode, Opening Hours (JSONB), Loyalty & Notification toggles
ALTER TABLE public.store_settings
    ADD COLUMN IF NOT EXISTS busy_mode TEXT NOT NULL DEFAULT 'normal',
    ADD COLUMN IF NOT EXISTS busy_extra_minutes INT NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS opening_hours JSONB NOT NULL DEFAULT '[]'::jsonb,
    ADD COLUMN IF NOT EXISTS loyalty_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    ADD COLUMN IF NOT EXISTS loyalty_points_per_pound INT NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS sms_notifications_enabled BOOLEAN NOT NULL DEFAULT TRUE;

-- 4. Track promo code used on orders
ALTER TABLE public.orders
    ADD COLUMN IF NOT EXISTS promo_code TEXT;

-- 5. Notification Audit Log (SMS / WhatsApp)
CREATE TABLE IF NOT EXISTS public.notification_logs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID REFERENCES public.orders(id) ON DELETE SET NULL,
    order_number INT,
    channel TEXT NOT NULL DEFAULT 'sms',
    recipient_phone TEXT NOT NULL,
    message TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'sent',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- RLS Policies
ALTER TABLE public.promo_codes ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.loyalty_accounts ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.notification_logs ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Public can read active promo codes"
    ON public.promo_codes FOR SELECT
    USING (is_active = TRUE OR public.is_admin());

CREATE POLICY "Admins can manage promo codes"
    ON public.promo_codes FOR ALL
    USING (public.is_admin())
    WITH CHECK (public.is_admin());

CREATE POLICY "Staff can view and update loyalty accounts"
    ON public.loyalty_accounts FOR ALL
    USING (public.is_staff())
    WITH CHECK (public.is_staff());

CREATE POLICY "Staff can view notification logs"
    ON public.notification_logs FOR SELECT
    USING (public.is_staff());

CREATE POLICY "Staff can insert notification logs"
    ON public.notification_logs FOR INSERT
    WITH CHECK (public.is_staff());

-- <<< END supabase/migrations/004_promos_loyalty_hours.sql

-- >>> BEGIN supabase/migrations/005_partial_refunds.sql
-- =============================================================================
-- iPOS v2 - Partial & Item-Level Refunds Support
-- Migration: 005_partial_refunds.sql
-- =============================================================================

ALTER TYPE public.payment_status ADD VALUE IF NOT EXISTS 'partially_refunded';

ALTER TABLE public.orders
    ADD COLUMN IF NOT EXISTS refunded_amount NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (refunded_amount >= 0),
    ADD COLUMN IF NOT EXISTS refund_reason TEXT,
    ADD COLUMN IF NOT EXISTS delivery_fee_refunded BOOLEAN NOT NULL DEFAULT FALSE;

ALTER TABLE public.order_items
    ADD COLUMN IF NOT EXISTS is_refunded BOOLEAN NOT NULL DEFAULT FALSE;

-- <<< END supabase/migrations/005_partial_refunds.sql

-- >>> BEGIN supabase/migrations/006_multi_restaurant_marketplace.sql
-- =============================================================================
-- iPOS v2 - Multi-Restaurant Marketplace, Reviews, Stripe Connect & Super Admin
-- Migration: 006_multi_restaurant_marketplace.sql
-- =============================================================================

-- 1. Extend user_role enum with super_admin (platform operator)
ALTER TYPE public.user_role ADD VALUE IF NOT EXISTS 'super_admin';

-- 2. Restaurants (Tenants on the Marketplace + EPOS Platform)
CREATE TABLE IF NOT EXISTS public.restaurants (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    slug TEXT NOT NULL UNIQUE,
    name TEXT NOT NULL,
    tagline TEXT,
    cuisines TEXT[] NOT NULL DEFAULT '{}',
    address_line1 TEXT NOT NULL DEFAULT '1 High Street',
    city TEXT NOT NULL DEFAULT 'London',
    postcode TEXT NOT NULL DEFAULT 'SW1A 1AA',
    latitude DOUBLE PRECISION,
    longitude DOUBLE PRECISION,
    phone TEXT,
    banner_gradient TEXT DEFAULT 'linear-gradient(135deg, #E65100 0%, #BF360C 60%, #212121 100%)',
    rating NUMERIC(3, 2) NOT NULL DEFAULT 4.80 CHECK (rating >= 0 AND rating <= 5),
    review_count INT NOT NULL DEFAULT 0,
    fsa_hygiene_rating INT NOT NULL DEFAULT 5 CHECK (fsa_hygiene_rating >= 0 AND fsa_hygiene_rating <= 5),
    default_delivery_fee NUMERIC(10, 2) NOT NULL DEFAULT 2.00 CHECK (default_delivery_fee >= 0),
    free_delivery_over NUMERIC(10, 2) NOT NULL DEFAULT 25.00 CHECK (free_delivery_over >= 0),
    minimum_delivery_order NUMERIC(10, 2) NOT NULL DEFAULT 10.00 CHECK (minimum_delivery_order >= 0),
    max_delivery_miles DOUBLE PRECISION NOT NULL DEFAULT 5.0 CHECK (max_delivery_miles > 0),
    estimated_delivery_minutes INT NOT NULL DEFAULT 30,
    busy_mode TEXT NOT NULL DEFAULT 'normal',
    busy_extra_minutes INT NOT NULL DEFAULT 15,
    stripe_account_id TEXT,
    stripe_onboarding_complete BOOLEAN NOT NULL DEFAULT FALSE,
    platform_fee_percent NUMERIC(5, 2) NOT NULL DEFAULT 3.00 CHECK (platform_fee_percent >= 0 AND platform_fee_percent <= 35),
    subscription_plan TEXT NOT NULL DEFAULT 'pro_epos', -- 'free_epos', 'pro_epos', 'marketplace_plus'
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    is_featured BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_restaurants_slug ON public.restaurants(slug);
CREATE INDEX idx_restaurants_active ON public.restaurants(is_active);
CREATE INDEX idx_restaurants_coords ON public.restaurants(latitude, longitude);

CREATE TRIGGER trg_restaurants_updated_at
    BEFORE UPDATE ON public.restaurants
    FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();

-- 3. Restaurant Staff Mapping (multi-tenant RBAC)
CREATE TABLE IF NOT EXISTS public.restaurant_staff (
    restaurant_id UUID NOT NULL REFERENCES public.restaurants(id) ON DELETE CASCADE,
    user_id UUID NOT NULL REFERENCES public.profiles(id) ON DELETE CASCADE,
    role public.user_role NOT NULL DEFAULT 'cashier',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (restaurant_id, user_id)
);

-- 4. Customer Reviews & Ratings per Restaurant
CREATE TABLE IF NOT EXISTS public.reviews (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    restaurant_id UUID NOT NULL REFERENCES public.restaurants(id) ON DELETE CASCADE,
    order_id UUID REFERENCES public.orders(id) ON DELETE SET NULL,
    customer_name TEXT NOT NULL,
    rating INT NOT NULL CHECK (rating >= 1 AND rating <= 5),
    comment TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_reviews_restaurant ON public.reviews(restaurant_id, created_at DESC);

-- 5. Add restaurant_id tenant scoping to existing tables (nullable for backward compatibility, indexed)
ALTER TABLE public.categories       ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE CASCADE;
ALTER TABLE public.menu_items       ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE CASCADE;
ALTER TABLE public.modifier_groups  ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE CASCADE;
ALTER TABLE public.orders           ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE SET NULL;
ALTER TABLE public.orders           ADD COLUMN IF NOT EXISTS platform_fee_amount NUMERIC(10, 2) NOT NULL DEFAULT 0.00;
ALTER TABLE public.promo_codes      ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE CASCADE;
ALTER TABLE public.loyalty_accounts ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE CASCADE;
ALTER TABLE public.notification_logs ADD COLUMN IF NOT EXISTS restaurant_id UUID REFERENCES public.restaurants(id) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_categories_restaurant ON public.categories(restaurant_id);
CREATE INDEX IF NOT EXISTS idx_menu_items_restaurant ON public.menu_items(restaurant_id);
CREATE INDEX IF NOT EXISTS idx_orders_restaurant ON public.orders(restaurant_id, created_at DESC);

-- 6. Multi-Tenant Helper Functions
CREATE OR REPLACE FUNCTION public.is_super_admin()
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT EXISTS (
        SELECT 1 FROM public.profiles
        WHERE id = auth.uid() AND role = 'super_admin'
    );
$$;

CREATE OR REPLACE FUNCTION public.is_restaurant_admin(target_restaurant_id UUID)
RETURNS BOOLEAN
LANGUAGE sql
STABLE
SECURITY DEFINER
SET search_path = public
AS $$
    SELECT public.is_super_admin()
        OR EXISTS (
            SELECT 1 FROM public.restaurant_staff
            WHERE user_id = auth.uid()
              AND restaurant_id = target_restaurant_id
              AND role = 'admin'
        );
$$;

-- 7. RLS Policies for new marketplace tables
ALTER TABLE public.restaurants ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.restaurant_staff ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.reviews ENABLE ROW LEVEL SECURITY;

CREATE POLICY "Public can view active restaurants"
    ON public.restaurants FOR SELECT
    USING (is_active = TRUE OR public.is_super_admin() OR public.is_restaurant_admin(id));

CREATE POLICY "Super admins and restaurant admins can update restaurant"
    ON public.restaurants FOR UPDATE
    USING (public.is_super_admin() OR public.is_restaurant_admin(id))
    WITH CHECK (public.is_super_admin() OR public.is_restaurant_admin(id));

CREATE POLICY "Super admins can create and delete restaurants"
    ON public.restaurants FOR ALL
    USING (public.is_super_admin())
    WITH CHECK (public.is_super_admin());

CREATE POLICY "Staff can view own restaurant_staff records"
    ON public.restaurant_staff FOR SELECT
    USING (user_id = auth.uid() OR public.is_super_admin() OR public.is_restaurant_admin(restaurant_id));

CREATE POLICY "Admins can manage restaurant_staff"
    ON public.restaurant_staff FOR ALL
    USING (public.is_super_admin() OR public.is_restaurant_admin(restaurant_id))
    WITH CHECK (public.is_super_admin() OR public.is_restaurant_admin(restaurant_id));

CREATE POLICY "Public can read reviews"
    ON public.reviews FOR SELECT
    USING (TRUE);

CREATE POLICY "Anyone can post a review"
    ON public.reviews FOR INSERT
    WITH CHECK (rating >= 1 AND rating <= 5);

CREATE POLICY "Super admins can moderate reviews"
    ON public.reviews FOR DELETE
    USING (public.is_super_admin());

-- <<< END supabase/migrations/006_multi_restaurant_marketplace.sql

-- >>> BEGIN supabase/seed.sql
-- =============================================================================
-- iPOS v2 - Sample UK Takeaway Seed Data
-- File: supabase/seed.sql
-- =============================================================================

-- Clear existing catalogue data (idempotent re-seed for local dev)
TRUNCATE TABLE public.item_modifier_groups,
               public.modifier_options,
               public.modifier_groups,
               public.menu_items,
               public.categories
RESTART IDENTITY CASCADE;

-- -----------------------------------------------------------------------------
-- 1. Categories (inspired by legacy iPOS UK takeaway categories)
-- -----------------------------------------------------------------------------
INSERT INTO public.categories (id, name, description, sort_order, is_active) VALUES
    ('10000000-0000-0000-0000-000000000001', 'Pizzas',       'Freshly stone-baked pizzas with homemade tomato sauce & mozzarella', 1, TRUE),
    ('10000000-0000-0000-0000-000000000002', 'Burgers',      'Flame-grilled beef & crispy chicken burgers in toasted brioche buns', 2, TRUE),
    ('10000000-0000-0000-0000-000000000003', 'Kebabs',       'Served in warm pitta or naan with fresh salad and choice of sauce',   3, TRUE),
    ('10000000-0000-0000-0000-000000000004', 'Garlic Bread', 'Freshly baked garlic breads & cheesy twists',                         4, TRUE),
    ('10000000-0000-0000-0000-000000000005', 'Side Orders',  'Fries, onion rings, nuggets & dips',                                  5, TRUE),
    ('10000000-0000-0000-0000-000000000006', 'Meal Deals',   'Great value bundles for one, two, or the whole family',               6, TRUE),
    ('10000000-0000-0000-0000-000000000007', 'Drinks',       'Chilled cans & 1.5L bottles',                                         7, TRUE);

-- -----------------------------------------------------------------------------
-- 2. Modifier Groups
-- -----------------------------------------------------------------------------
INSERT INTO public.modifier_groups (id, name, min_selections, max_selections) VALUES
    ('20000000-0000-0000-0000-000000000001', 'Choose Your Size',        1, 1),
    ('20000000-0000-0000-0000-000000000002', 'Choose Your Crust',       1, 1),
    ('20000000-0000-0000-0000-000000000003', 'Add Extra Toppings',      0, 5),
    ('20000000-0000-0000-0000-000000000004', 'Burger Size',             1, 1),
    ('20000000-0000-0000-0000-000000000005', 'Make It a Meal',          0, 1),
    ('20000000-0000-0000-0000-000000000006', 'Choose Your Salad',       0, 5),
    ('20000000-0000-0000-0000-000000000007', 'Choose Your Sauce',       1, 2),
    ('20000000-0000-0000-0000-000000000008', 'Choose Your Drink',       1, 1);

-- -----------------------------------------------------------------------------
-- 3. Modifier Options
-- -----------------------------------------------------------------------------
INSERT INTO public.modifier_options (id, group_id, name, price_delta, sort_order) VALUES
    -- Pizza Size
    ('30000000-0000-0000-0000-000000000001', '20000000-0000-0000-0000-000000000001', '10" Regular', 0.00, 1),
    ('30000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000001', '12" Large',   2.50, 2),
    ('30000000-0000-0000-0000-000000000003', '20000000-0000-0000-0000-000000000001', '14" X-Large', 4.50, 3),

    -- Pizza Crust
    ('30000000-0000-0000-0000-000000000011', '20000000-0000-0000-0000-000000000002', 'Original Thin', 0.00, 1),
    ('30000000-0000-0000-0000-000000000012', '20000000-0000-0000-0000-000000000002', 'Deep Pan',      0.50, 2),
    ('30000000-0000-0000-0000-000000000013', '20000000-0000-0000-0000-000000000002', 'Stuffed Crust', 2.00, 3),

    -- Extra Pizza Toppings
    ('30000000-0000-0000-0000-000000000021', '20000000-0000-0000-0000-000000000003', 'Extra Cheese', 1.20, 1),
    ('30000000-0000-0000-0000-000000000022', '20000000-0000-0000-0000-000000000003', 'Pepperoni',    1.50, 2),
    ('30000000-0000-0000-0000-000000000023', '20000000-0000-0000-0000-000000000003', 'Jalapenos',    1.00, 3),
    ('30000000-0000-0000-0000-000000000024', '20000000-0000-0000-0000-000000000003', 'Mushrooms',    1.00, 4),
    ('30000000-0000-0000-0000-000000000025', '20000000-0000-0000-0000-000000000003', 'Red Onions',   0.80, 5),

    -- Burger Size
    ('30000000-0000-0000-0000-000000000031', '20000000-0000-0000-0000-000000000004', 'Quarter Pounder (1/4 lb)', 0.00, 1),
    ('30000000-0000-0000-0000-000000000032', '20000000-0000-0000-0000-000000000004', 'Half Pounder (1/2 lb)',    1.80, 2),

    -- Make It a Meal
    ('30000000-0000-0000-0000-000000000041', '20000000-0000-0000-0000-000000000005', 'Add Regular Fries & Can', 2.50, 1),
    ('30000000-0000-0000-0000-000000000042', '20000000-0000-0000-0000-000000000005', 'Add Cheesy Fries & Can',  3.30, 2),

    -- Salad Options
    ('30000000-0000-0000-0000-000000000051', '20000000-0000-0000-0000-000000000006', 'All Salad',   0.00, 1),
    ('30000000-0000-0000-0000-000000000052', '20000000-0000-0000-0000-000000000006', 'No Onions',   0.00, 2),
    ('30000000-0000-0000-0000-000000000053', '20000000-0000-0000-0000-000000000006', 'No Tomatoes', 0.00, 3),
    ('30000000-0000-0000-0000-000000000054', '20000000-0000-0000-0000-000000000006', 'Lettuce Only', 0.00, 4),
    ('30000000-0000-0000-0000-000000000055', '20000000-0000-0000-0000-000000000006', 'No Salad',    0.00, 5),

    -- Sauce Options
    ('30000000-0000-0000-0000-000000000061', '20000000-0000-0000-0000-000000000007', 'Garlic Mayo', 0.00, 1),
    ('30000000-0000-0000-0000-000000000062', '20000000-0000-0000-0000-000000000007', 'Chilli Sauce', 0.00, 2),
    ('30000000-0000-0000-0000-000000000063', '20000000-0000-0000-0000-000000000007', 'Mint Yoghurt', 0.00, 3),
    ('30000000-0000-0000-0000-000000000064', '20000000-0000-0000-0000-000000000007', 'BBQ Sauce',   0.00, 4),
    ('30000000-0000-0000-0000-000000000065', '20000000-0000-0000-0000-000000000007', 'No Sauce',    0.00, 5),

    -- Meal Drink
    ('30000000-0000-0000-0000-000000000071', '20000000-0000-0000-0000-000000000008', 'Cola (330ml)',       0.00, 1),
    ('30000000-0000-0000-0000-000000000072', '20000000-0000-0000-0000-000000000008', 'Diet Cola (330ml)',  0.00, 2),
    ('30000000-0000-0000-0000-000000000073', '20000000-0000-0000-0000-000000000008', 'Lemonade (330ml)',   0.00, 3),
    ('30000000-0000-0000-0000-000000000074', '20000000-0000-0000-0000-000000000008', 'Orange Soda (330ml)', 0.00, 4);

-- -----------------------------------------------------------------------------
-- 4. Menu Items
-- -----------------------------------------------------------------------------
INSERT INTO public.menu_items (id, category_id, name, description, base_price, allergens, is_available, sort_order) VALUES
    -- Pizzas
    ('40000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'Margherita',       'Rich tomato base with 100% mozzarella cheese and oregano',                8.50, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', 'Pepperoni Feast',  'Double pepperoni and extra mozzarella cheese',                           10.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', 'BBQ Chicken',      'Smoky BBQ base, chargrilled chicken, red onions & sweetcorn',            10.90, ARRAY['Gluten', 'Dairy'], TRUE, 3),
    ('40000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000001', 'Meat Feast',       'Pepperoni, spiced beef, ham, and chicken breast',                        11.50, ARRAY['Gluten', 'Dairy'], TRUE, 4),
    ('40000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000001', 'Veggie Supreme',   'Mushrooms, peppers, red onions, sweetcorn & black olives',                9.90, ARRAY['Gluten', 'Dairy'], TRUE, 5),

    -- Burgers
    ('40000000-0000-0000-0000-000000000011', '10000000-0000-0000-0000-000000000002', 'Classic Cheeseburger', 'Flame-grilled beef patty with melted cheddar, lettuce & burger sauce', 5.90, ARRAY['Gluten', 'Dairy', 'Sesame'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000012', '10000000-0000-0000-0000-000000000002', 'Crispy Chicken Fillet', 'Southern-fried chicken breast fillet with mayo & crisp lettuce',      6.20, ARRAY['Gluten', 'Eggs'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000013', '10000000-0000-0000-0000-000000000002', 'Peri-Peri Tower',      'Spicy peri chicken fillet with hash brown, cheese & peri mayo',        6.90, ARRAY['Gluten', 'Dairy', 'Eggs'], TRUE, 3),

    -- Kebabs
    ('40000000-0000-0000-0000-000000000021', '10000000-0000-0000-0000-000000000003', 'Donner Kebab',         'Seasoned lamb donner carved fresh in warm pitta bread',                7.50, ARRAY['Gluten'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000022', '10000000-0000-0000-0000-000000000003', 'Chicken Tikka Kebab',  'Marinated chicken breast skewers grilled over charcoal',               8.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000023', '10000000-0000-0000-0000-000000000003', 'House Special Mix',    'Lamb donner, chicken tikka & seekh kebab on fresh naan',              11.20, ARRAY['Gluten', 'Dairy'], TRUE, 3),

    -- Garlic Bread
    ('40000000-0000-0000-0000-000000000031', '10000000-0000-0000-0000-000000000004', 'Garlic Bread (10")',        'Fresh pizza dough brushed with garlic herb butter',               4.50, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000032', '10000000-0000-0000-0000-000000000004', 'Cheesy Garlic Bread (10")', 'Topped with garlic herb butter and melted mozzarella',            5.50, ARRAY['Gluten', 'Dairy'], TRUE, 2),

    -- Side Orders
    ('40000000-0000-0000-0000-000000000041', '10000000-0000-0000-0000-000000000005', 'Regular Fries',        'Golden skin-on French fries',                                          2.80, ARRAY[]::TEXT[], TRUE, 1),
    ('40000000-0000-0000-0000-000000000042', '10000000-0000-0000-0000-000000000005', 'Cheesy Chips',         'Hot chips topped with melted mozzarella & cheddar',                    4.20, ARRAY['Dairy'], TRUE, 2),
    ('40000000-0000-0000-0000-000000000043', '10000000-0000-0000-0000-000000000005', 'Onion Rings (8 pcs)',  'Crispy battered onion rings',                                          3.50, ARRAY['Gluten'], TRUE, 3),
    ('40000000-0000-0000-0000-000000000044', '10000000-0000-0000-0000-000000000005', 'Chicken Nuggets (8 pcs)', 'Crispy 100% chicken breast nuggets with dip',                       4.50, ARRAY['Gluten'], TRUE, 4),

    -- Meal Deals
    ('40000000-0000-0000-0000-000000000051', '10000000-0000-0000-0000-000000000006', 'Solo Pizza Deal',      'Any 10" pizza, regular fries & a 330ml can',                          11.99, ARRAY['Gluten', 'Dairy'], TRUE, 1),
    ('40000000-0000-0000-0000-000000000052', '10000000-0000-0000-0000-000000000006', 'Family Feast Box',     'Two 12" pizzas, cheesy garlic bread, 2 regular fries & 1.5L bottle',  26.99, ARRAY['Gluten', 'Dairy'], TRUE, 2),

    -- Drinks
    ('40000000-0000-0000-0000-000000000061', '10000000-0000-0000-0000-000000000007', 'Cola Can (330ml)',       'Ice-cold 330ml can',                                                 1.50, ARRAY[]::TEXT[], TRUE, 1),
    ('40000000-0000-0000-0000-000000000062', '10000000-0000-0000-0000-000000000007', 'Lemonade Can (330ml)',   'Ice-cold 330ml can',                                                 1.50, ARRAY[]::TEXT[], TRUE, 2),
    ('40000000-0000-0000-0000-000000000063', '10000000-0000-0000-0000-000000000007', 'Cola Bottle (1.5L)',     'Chilled sharing bottle',                                             3.20, ARRAY[]::TEXT[], TRUE, 3);

-- -----------------------------------------------------------------------------
-- 5. Link Menu Items to Modifier Groups
-- -----------------------------------------------------------------------------
-- All Pizzas -> Size, Crust, Extra Toppings
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000001'::UUID, 1),
        ('20000000-0000-0000-0000-000000000002'::UUID, 2),
        ('20000000-0000-0000-0000-000000000003'::UUID, 3)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000001';

-- All Burgers -> Burger Size, Make It a Meal, Sauce
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000004'::UUID, 1),
        ('20000000-0000-0000-0000-000000000005'::UUID, 2),
        ('20000000-0000-0000-0000-000000000007'::UUID, 3)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000002';

-- All Kebabs -> Salad, Sauce
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order)
SELECT mi.id, mg.id, mg.sort_ord
FROM public.menu_items mi
CROSS JOIN (
    VALUES
        ('20000000-0000-0000-0000-000000000006'::UUID, 1),
        ('20000000-0000-0000-0000-000000000007'::UUID, 2)
) AS mg(id, sort_ord)
WHERE mi.category_id = '10000000-0000-0000-0000-000000000003';

-- Solo Pizza Deal -> Choose Your Drink
INSERT INTO public.item_modifier_groups (menu_item_id, modifier_group_id, sort_order) VALUES
    ('40000000-0000-0000-0000-000000000051', '20000000-0000-0000-0000-000000000008', 1);

-- <<< END supabase/seed.sql

-- >>> BEGIN Starter Marketplace Restaurants Seed
INSERT INTO public.restaurants (
    id, slug, name, tagline, cuisines, address_line1, city, postcode, latitude, longitude, phone,
    banner_gradient, rating, review_count, fsa_hygiene_rating,
    default_delivery_fee, free_delivery_over, minimum_delivery_order, max_delivery_miles,
    estimated_delivery_minutes, busy_mode, busy_extra_minutes, platform_fee_percent,
    subscription_plan, is_active, is_featured
) VALUES
    ('90000000-0000-0000-0000-000000000001', 'ipos-stone-pizza', 'iPOS Stone Pizza & Grill',
     'Artisan stone-baked pizzas, flame-grilled burgers & house kebabs', ARRAY['Pizza', 'Burgers', 'Kebabs'],
     '1 High Street', 'London', 'SW1A 1AA', 51.5014, -0.1419, '020 7946 0001',
     'linear-gradient(135deg, #E65100 0%, #BF360C 60%, #212121 100%)', 4.9, 214, 5,
     1.50, 25.00, 10.00, 5.0, 25, 'normal', 15, 3.00, 'pro_epos', TRUE, TRUE),
    ('90000000-0000-0000-0000-000000000002', 'smash-burger-hq', 'Smash Burger HQ',
     'Double-smashed Angus beef, crispy peri chicken & loaded fries', ARRAY['Burgers', 'Chicken', 'Sides'],
     '42 Victoria Street', 'London', 'SW1H 9AJ', 51.4995, -0.1357, '020 7946 0002',
     'linear-gradient(135deg, #F57C00 0%, #E65100 55%, #1A1A1A 100%)', 4.7, 148, 5,
     2.00, 20.00, 12.00, 4.5, 30, 'normal', 15, 3.50, 'marketplace_plus', TRUE, TRUE),
    ('90000000-0000-0000-0000-000000000003', 'istanbul-charcoal-grill', 'Istanbul Charcoal Grill',
     'Authentic lamb donner, charcoal chicken shish & fresh clay-oven naan', ARRAY['Kebabs', 'Grill', 'Wraps'],
     '18 Whitehall Road', 'London', 'SW1A 2AA', 51.5034, -0.1276, '020 7946 0003',
     'linear-gradient(135deg, #8E24AA 0%, #4A148C 60%, #1C1C1C 100%)', 4.8, 186, 5,
     1.99, 30.00, 12.00, 5.5, 35, 'normal', 15, 3.00, 'pro_epos', TRUE, FALSE),
    ('90000000-0000-0000-0000-000000000004', 'spice-garden-kitchen', 'Spice Garden Kitchen',
     'Modern Indian curries, tandoori grills & aromatic biryanis', ARRAY['Indian', 'Curry', 'Grill'],
     '77 Strutton Ground', 'London', 'SW1P 2HY', 51.4979, -0.1342, '020 7946 0004',
     'linear-gradient(135deg, #C62828 0%, #8E0000 55%, #1E1E1E 100%)', 4.6, 95, 4,
     2.50, 25.00, 15.00, 6.0, 40, 'normal', 15, 4.00, 'free_epos', TRUE, FALSE),
    ('90000000-0000-0000-0000-000000000005', 'golden-wok-express', 'Golden Wok Express',
     'Salt & pepper boxes, wok-fired noodles & crispy aromatic duck', ARRAY['Chinese', 'Noodles', 'Asian'],
     '9 Pimlico Road', 'London', 'SW1W 8NA', 51.4908, -0.1536, '020 7946 0005',
     'linear-gradient(135deg, #00897B 0%, #004D40 60%, #1B1B1B 100%)', 4.7, 112, 5,
     2.00, 22.00, 12.00, 5.0, 30, 'busy', 15, 3.00, 'pro_epos', TRUE, TRUE)
ON CONFLICT (slug) DO NOTHING;
-- <<< END Starter Marketplace Restaurants Seed
