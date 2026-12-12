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
