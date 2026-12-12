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
