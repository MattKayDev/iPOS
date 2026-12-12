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
