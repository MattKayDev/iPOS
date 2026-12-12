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
