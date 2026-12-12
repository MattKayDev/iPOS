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
