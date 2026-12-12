import { Router, Request, Response } from 'express';
import crypto from 'crypto';
import Stripe from 'stripe';
import { z } from 'zod';
import { config } from '../config';
import { getSupabaseAdmin } from '../lib/supabase';
import { calculateDeliveryQuote } from './delivery';
import { requireSupabaseRole } from '../middleware/auth';
import { createRateLimiter } from '../middleware/rateLimit';

const router = Router();
const requireAdmin = requireSupabaseRole(['admin', 'super_admin']);
const checkoutRateLimiter = createRateLimiter({
  windowMs: 60_000,
  maxRequests: 30,
  message: 'Too many checkout attempts. Please wait a moment and try again.',
});

const stripeClient = config.stripe.isConfigured
  ? new Stripe(config.stripe.secretKey)
  : null;

let demoOrderSequence = 1001;

const createIntentSchema = z.object({
  restaurantId: z.string().uuid().optional().nullable(),
  stripeConnectedAccountId: z.string().max(80).optional().nullable(),
  platformFeePercent: z.number().min(0).max(35).optional().nullable(),
  fulfillmentType: z.enum(['collection', 'delivery']).default('collection'),
  customerName: z.string().max(120).optional().nullable(),
  customerPhone: z.string().max(40).optional().nullable(),
  deliveryAddress: z.string().max(300).optional().nullable(),
  deliveryPostcode: z.string().max(16).optional().nullable(),
  promoCode: z.string().max(40).optional().nullable(),
  notes: z.string().max(500).optional().nullable(),
  customerId: z.string().uuid().optional().nullable(),
  items: z
    .array(
      z.object({
        menuItemId: z.string().uuid(),
        quantity: z.number().int().min(1).max(50),
        selectedModifierOptionIds: z.array(z.string().uuid()).default([]),
        notes: z.string().max(250).optional(),
      })
    )
    .min(1, 'Order must contain at least one item.'),
});

function roundCurrency(value: number): number {
  return Math.round(value * 100) / 100;
}

/**
 * POST /api/checkout/create-intent
 * Server-side price validation against Supabase + Order creation + Stripe PaymentIntent
 */
router.post('/checkout/create-intent', checkoutRateLimiter, async (req: Request, res: Response) => {
  const parsed = createIntentSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({
      error: parsed.error.issues[0]?.message ?? 'Invalid checkout payload.',
    });
    return;
  }

  const payload = parsed.data;
  const supabase = getSupabaseAdmin();

  // Calculate delivery fee server-side when delivery is requested
  let deliveryFee = 0;
  let normalizedPostcode: string | null = null;
  if (payload.fulfillmentType === 'delivery') {
    if (!payload.deliveryPostcode) {
      res.status(400).json({ error: 'Delivery postcode is required.' });
      return;
    }
    const quote = await calculateDeliveryQuote(payload.deliveryPostcode);
    if (!quote.deliverable) {
      res.status(400).json({ error: quote.message ?? 'Address is outside delivery radius.' });
      return;
    }
    deliveryFee = quote.deliveryFee;
    normalizedPostcode = quote.normalizedPostcode;
  }

  // Demo Mode fallback if Supabase or Stripe keys are not yet configured
  if (!supabase || !stripeClient) {
    const demoOrderId = crypto.randomUUID();
    const demoOrderNumber = demoOrderSequence++;
    const demoSubtotal = roundCurrency(
      payload.items.reduce((sum, item) => sum + item.quantity * 9.5, 0)
    );
    const demoTotal = roundCurrency(demoSubtotal + deliveryFee);

    res.json({
      orderId: demoOrderId,
      orderNumber: demoOrderNumber,
      clientSecret: `pi_demo_${demoOrderId}_secret_demo`,
      paymentIntentId: `pi_demo_${demoOrderId}`,
      subtotal: demoSubtotal,
      deliveryFee,
      total: demoTotal,
      isDemo: true,
    });
    return;
  }

  try {
    // 0. Enforce server-side Busy/Paused mode check from store_settings
    const { data: storeRow } = await supabase
      .from('store_settings')
      .select('busy_mode')
      .eq('id', 1)
      .maybeSingle();

    if (storeRow?.busy_mode === 'paused') {
      res.status(409).json({
        error: 'Online ordering is temporarily paused while the kitchen catches up. Please try again shortly.',
      });
      return;
    }
    // 1. Fetch authoritative menu_items & modifier_options from Supabase
    const itemIds = [...new Set(payload.items.map((i) => i.menuItemId))];
    const modifierIds = [
      ...new Set(payload.items.flatMap((i) => i.selectedModifierOptionIds)),
    ];

    const { data: dbItems, error: itemsErr } = await supabase
      .from('menu_items')
      .select('id, name, base_price, is_available')
      .in('id', itemIds);

    if (itemsErr || !dbItems) {
      throw new Error(itemsErr?.message ?? 'Failed to fetch menu items.');
    }

    const itemMap = new Map(dbItems.map((i) => [i.id, i]));

    let modifierMap = new Map<
      string,
      { id: string; group_id: string; name: string; price_delta: number }
    >();

    if (modifierIds.length > 0) {
      const { data: dbMods, error: modsErr } = await supabase
        .from('modifier_options')
        .select('id, group_id, name, price_delta')
        .in('id', modifierIds);

      if (modsErr) {
        throw new Error(modsErr.message);
      }
      modifierMap = new Map((dbMods ?? []).map((m) => [m.id, m]));
    }

    // 2. Recompute authoritative line totals server-side (prevents client price tampering)
    const validatedOrderItems = payload.items.map((input) => {
      const dbItem = itemMap.get(input.menuItemId);
      if (!dbItem || !dbItem.is_available) {
        throw new Error(`Menu item ${input.menuItemId} is unavailable.`);
      }

      const selectedModifiers = input.selectedModifierOptionIds.map((optId) => {
        const mod = modifierMap.get(optId);
        if (!mod) {
          throw new Error(`Modifier option ${optId} is invalid.`);
        }
        return {
          groupId: mod.group_id,
          optionId: mod.id,
          optionName: mod.name,
          priceDelta: Number(mod.price_delta),
        };
      });

      const modifierSum = selectedModifiers.reduce((s, m) => s + m.priceDelta, 0);
      const unitPrice = roundCurrency(Number(dbItem.base_price) + modifierSum);
      const lineTotal = roundCurrency(unitPrice * input.quantity);

      return {
        menu_item_id: dbItem.id,
        item_name_snapshot: dbItem.name,
        quantity: input.quantity,
        unit_price: unitPrice,
        selected_modifiers: selectedModifiers,
        line_total: lineTotal,
      };
    });

    const subtotal = roundCurrency(
      validatedOrderItems.reduce((sum, i) => sum + i.line_total, 0)
    );

    // 2b. Validate & apply promo code server-side (prevents unapplied or spoofed discounts)
    let discountAmount = 0;
    let appliedPromoCode: string | null = null;
    if (payload.promoCode && payload.promoCode.trim().length > 0) {
      const code = payload.promoCode.trim().toUpperCase();
      const { data: promo } = await supabase
        .from('promo_codes')
        .select('id, code, discount_type, discount_value, min_order_amount, is_active, expires_at')
        .ilike('code', code)
        .maybeSingle();

      if (promo && promo.is_active) {
        const notExpired = !promo.expires_at || new Date(promo.expires_at) >= new Date();
        if (notExpired && subtotal >= Number(promo.min_order_amount)) {
          appliedPromoCode = promo.code;
          discountAmount =
            promo.discount_type === 'percentage'
              ? roundCurrency((subtotal * Math.min(100, Math.max(0, Number(promo.discount_value)))) / 100)
              : Math.min(subtotal, roundCurrency(Number(promo.discount_value)));
        }
      }
    }

    const total = Math.max(0, roundCurrency(subtotal - discountAmount + deliveryFee));

    // 3. Create Order in Supabase in awaiting_payment state
    const { data: createdOrder, error: orderErr } = await supabase
      .from('orders')
      .insert({
        customer_id: payload.customerId ?? null,
        source: 'web_storefront',
        fulfillment_type: payload.fulfillmentType,
        status: 'awaiting_payment',
        payment_method: 'stripe_online',
        payment_status: 'unpaid',
        customer_name: payload.customerName ?? null,
        customer_phone: payload.customerPhone ?? null,
        delivery_address: payload.deliveryAddress ?? null,
        delivery_postcode: normalizedPostcode,
        subtotal,
        delivery_fee: deliveryFee,
        discount_amount: discountAmount,
        promo_code: appliedPromoCode,
        total,
        notes: payload.notes ?? null,
      })
      .select('id, order_number')
      .single();

    if (orderErr || !createdOrder) {
      throw new Error(orderErr?.message ?? 'Failed to create order.');
    }

    const itemsToInsert = validatedOrderItems.map((i) => ({
      ...i,
      order_id: createdOrder.id,
    }));

    const { error: lineErr } = await supabase
      .from('order_items')
      .insert(itemsToInsert);

    if (lineErr) {
      throw new Error(lineErr.message);
    }

    // 4. Create Stripe PaymentIntent (GBP pence) — with Stripe Connect Express destination charge if connected!
    const amountPence = Math.round(total * 100);
    const feePct = Math.min(35, Math.max(0, payload.platformFeePercent ?? 3.0));
    const appFeePence = payload.stripeConnectedAccountId
      ? Math.round((amountPence * feePct) / 100)
      : undefined;

    const intentParams: Stripe.PaymentIntentCreateParams = {
      amount: amountPence,
      currency: 'gbp',
      automatic_payment_methods: { enabled: true },
      metadata: {
        order_id: createdOrder.id,
        order_number: String(createdOrder.order_number),
        restaurant_id: payload.restaurantId ?? '',
        store_name: config.store.name,
      },
    };

    if (payload.stripeConnectedAccountId && payload.stripeConnectedAccountId.startsWith('acct_')) {
      intentParams.transfer_data = { destination: payload.stripeConnectedAccountId };
      if (appFeePence && appFeePence > 0) {
        intentParams.application_fee_amount = appFeePence;
      }
    }

    const paymentIntent = await stripeClient.paymentIntents.create(intentParams);

    // Save stripe_payment_intent_id onto order
    await supabase
      .from('orders')
      .update({ stripe_payment_intent_id: paymentIntent.id })
      .eq('id', createdOrder.id);

    res.json({
      orderId: createdOrder.id,
      orderNumber: createdOrder.order_number,
      clientSecret: paymentIntent.client_secret,
      paymentIntentId: paymentIntent.id,
      subtotal,
      deliveryFee,
      total,
      isDemo: false,
    });
  } catch (err) {
    const message = err instanceof Error ? err.message : 'Checkout failed.';
    console.error('[stripe] create-intent error:', message);
    res.status(400).json({ error: message });
  }
});

/**
 * POST /api/webhooks/stripe
 * NOTE: Mounted with express.raw({ type: 'application/json' }) in server.ts
 */
export async function stripeWebhookHandler(
  req: Request,
  res: Response
): Promise<void> {
  if (!stripeClient || !config.stripe.webhookSecret) {
    res.status(503).json({ error: 'Stripe webhook is not configured.' });
    return;
  }

  const signature = req.headers['stripe-signature'];
  if (!signature || typeof signature !== 'string') {
    res.status(400).json({ error: 'Missing stripe-signature header.' });
    return;
  }

  let event: Stripe.Event;
  try {
    event = stripeClient.webhooks.constructEvent(
      req.body as Buffer,
      signature,
      config.stripe.webhookSecret
    );
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Invalid signature';
    console.error('[stripe] Webhook signature verification failed:', msg);
    res.status(400).send(`Webhook Error: ${msg}`);
    return;
  }

  const supabase = getSupabaseAdmin();
  if (!supabase) {
    res.status(500).json({ error: 'Supabase admin client is not configured.' });
    return;
  }

  if (event.type === 'payment_intent.succeeded') {
    const pi = event.data.object as Stripe.PaymentIntent;
    const orderId = pi.metadata?.order_id;

    const query = orderId
      ? supabase
          .from('orders')
          .update({ payment_status: 'paid', status: 'pending' })
          .eq('id', orderId)
      : supabase
          .from('orders')
          .update({ payment_status: 'paid', status: 'pending' })
          .eq('stripe_payment_intent_id', pi.id);

    const { error } = await query;
    if (error) {
      console.error('[stripe] Failed to mark order paid:', error.message);
      res.status(500).json({ error: 'Failed to update order status.' });
      return;
    }

    console.log(`[stripe] Order ${orderId ?? pi.id} marked paid -> pending.`);
  } else if (event.type === 'payment_intent.payment_failed') {
    const pi = event.data.object as Stripe.PaymentIntent;
    console.warn(`[stripe] Payment failed for PaymentIntent ${pi.id}`);
  } else if (event.type === 'charge.refunded') {
    const charge = event.data.object as Stripe.Charge;
    if (typeof charge.payment_intent === 'string') {
      await supabase
        .from('orders')
        .update({ payment_status: 'refunded', status: 'cancelled' })
        .eq('stripe_payment_intent_id', charge.payment_intent);
    }
  }

  res.json({ received: true });
}

/**
 * POST /api/connect/onboard
 * Creates a Stripe Connect Express Account + Onboarding Link for a restaurant tenant.
 */
const connectOnboardSchema = z.object({
  restaurantId: z.string().uuid(),
  restaurantName: z.string().min(2).max(120),
  email: z.string().email().optional().nullable(),
  returnUrl: z.string().url().optional(),
  refreshUrl: z.string().url().optional(),
});

router.post('/connect/onboard', requireAdmin, async (req: Request, res: Response) => {
  const parsed = connectOnboardSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({ ok: false, message: parsed.error.issues[0]?.message ?? 'Invalid Connect request.' });
    return;
  }

  const { restaurantId, restaurantName, email, returnUrl, refreshUrl } = parsed.data;

  if (!stripeClient) {
    const demoAcctId = `acct_demo_${restaurantId.replace(/-/g, '').slice(0, 12)}`;
    res.json({
      ok: true,
      accountId: demoAcctId,
      onboardingUrl: null,
      isDemo: true,
      message: `Demo Stripe Connect account (${demoAcctId}) linked for ${restaurantName}. Add STRIPE_SECRET_KEY to enable live Express onboarding.`,
    });
    return;
  }

  try {
    const account = await stripeClient.accounts.create({
      type: 'express',
      country: 'GB',
      email: email ?? undefined,
      business_profile: { name: restaurantName },
      capabilities: {
        card_payments: { requested: true },
        transfers: { requested: true },
      },
      metadata: { restaurant_id: restaurantId },
    });

    const base = returnUrl ?? `http://localhost:${config.port}/platform`;
    const link = await stripeClient.accountLinks.create({
      account: account.id,
      refresh_url: refreshUrl ?? base,
      return_url: base,
      type: 'account_onboarding',
    });

    const supabase = getSupabaseAdmin();
    if (supabase) {
      await supabase
        .from('restaurants')
        .update({ stripe_account_id: account.id })
        .eq('id', restaurantId);
    }

    res.json({
      ok: true,
      accountId: account.id,
      onboardingUrl: link.url,
      isDemo: false,
      message: 'Stripe Connect Express onboarding link created.',
    });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Stripe Connect onboarding failed.';
    console.error('[stripe-connect] onboard error:', msg);
    res.status(400).json({ ok: false, message: msg });
  }
});

router.get('/connect/status/:accountId', requireAdmin, async (req: Request, res: Response) => {
  const accountId = String(req.params.accountId ?? '');
  if (!stripeClient || accountId.startsWith('acct_demo_')) {
    res.json({ accountId, chargesEnabled: true, payoutsEnabled: true, isDemo: true });
    return;
  }

  try {
    const acct = await stripeClient.accounts.retrieve(accountId);
    res.json({
      accountId: acct.id,
      chargesEnabled: acct.charges_enabled,
      payoutsEnabled: acct.payouts_enabled,
      isDemo: false,
    });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Unable to check account status.';
    res.status(400).json({ error: msg });
  }
});

export default router;
