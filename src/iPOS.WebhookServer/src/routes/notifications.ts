import { Router, Request, Response } from 'express';
import { z } from 'zod';
import { config } from '../config';
import { requireSupabaseRole } from '../middleware/auth';

const router = Router();
const requireStaff = requireSupabaseRole(['cashier', 'kitchen', 'admin', 'super_admin']);

const notificationSchema = z.object({
  orderId: z.string().optional(),
  orderNumber: z.number().int().positive(),
  customerPhone: z.string().min(6).max(32),
  customerName: z.string().max(120).optional(),
  status: z.string().min(2).max(40),
  fulfillmentType: z.string().optional(),
  storeName: z.string().max(120).optional(),
  channel: z.enum(['sms', 'whatsapp']).default('sms'),
});

function normalizeUkPhoneToE164(raw: string): string {
  const digits = raw.replace(/[^\d+]/g, '');
  if (digits.startsWith('+')) return digits;
  if (digits.startsWith('0')) return `+44${digits.slice(1)}`;
  return `+44${digits}`;
}

function buildStatusMessage(
  storeName: string,
  orderNumber: number,
  status: string,
  fulfillmentType?: string
): string {
  switch (status.toLowerCase()) {
    case 'preparing':
      return `${storeName}: Your order #${orderNumber} is now being freshly prepared in our kitchen!`;
    case 'ready':
      return fulfillmentType === 'delivery'
        ? `${storeName}: Your order #${orderNumber} is cooked and ready for our driver!`
        : `${storeName}: Your order #${orderNumber} is READY for collection!`;
    case 'out_for_delivery':
      return `${storeName}: Good news! Your order #${orderNumber} is now OUT FOR DELIVERY and on its way to you.`;
    case 'completed':
      return `${storeName}: Order #${orderNumber} is complete. Thank you for ordering direct with us!`;
    default:
      return `${storeName}: Update on order #${orderNumber} — status is now ${status}.`;
  }
}

router.post('/order-status', requireStaff, async (req: Request, res: Response) => {
  const parsed = notificationSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({ sent: false, error: parsed.error.issues[0]?.message ?? 'Invalid payload.' });
    return;
  }

  const data = parsed.data;
  const storeName = data.storeName || config.store.name;
  const message = buildStatusMessage(storeName, data.orderNumber, data.status, data.fulfillmentType);
  const toPhone = normalizeUkPhoneToE164(data.customerPhone);

  if (!config.twilio.isConfigured) {
    console.log(`[notifications][DEMO ${data.channel.toUpperCase()}] -> ${toPhone}: ${message}`);
    res.json({
      sent: true,
      demo: true,
      channel: data.channel,
      recipientPhone: toPhone,
      message,
      status: 'demo_logged',
    });
    return;
  }

  try {
    const isWhatsApp = data.channel === 'whatsapp' && Boolean(config.twilio.whatsappFrom);
    const from = isWhatsApp ? config.twilio.whatsappFrom : config.twilio.fromNumber;
    const to = isWhatsApp ? `whatsapp:${toPhone}` : toPhone;

    const body = new URLSearchParams({ To: to, From: from, Body: message });
    const auth = Buffer.from(`${config.twilio.accountSid}:${config.twilio.authToken}`).toString('base64');

    const twilioRes = await fetch(
      `https://api.twilio.com/2010-04-01/Accounts/${encodeURIComponent(config.twilio.accountSid)}/Messages.json`,
      {
        method: 'POST',
        headers: {
          Authorization: `Basic ${auth}`,
          'Content-Type': 'application/x-www-form-urlencoded',
        },
        body: body.toString(),
        signal: AbortSignal.timeout(5000),
      }
    );

    if (!twilioRes.ok) {
      const errText = await twilioRes.text();
      console.error('[notifications] Twilio error:', errText);
      res.status(502).json({ sent: false, error: 'Twilio API rejected message.', status: 'failed', message });
      return;
    }

    res.json({
      sent: true,
      demo: false,
      channel: isWhatsApp ? 'whatsapp' : 'sms',
      recipientPhone: toPhone,
      message,
      status: 'sent',
    });
  } catch (err) {
    const msg = err instanceof Error ? err.message : 'Notification dispatch failed';
    console.error('[notifications] error:', msg);
    res.status(500).json({ sent: false, error: msg, status: 'failed', message });
  }
});

export default router;
