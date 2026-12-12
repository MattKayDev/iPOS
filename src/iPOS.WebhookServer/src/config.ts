import dotenv from 'dotenv';

dotenv.config();

export interface DeliveryTier {
  maxMiles: number;
  fee: number;
  minOrder: number;
  estimatedMinutes: number;
}

export const config = {
  port: Number(process.env.PORT ?? 3000),
  nodeEnv: process.env.NODE_ENV ?? 'development',
  basePath: (process.env.BASE_PATH ?? '/iposv2').replace(/\/+$/, ''),
  corsOrigins: (process.env.CORS_ORIGIN ?? '')
    .split(',')
    .map((o) => o.trim())
    .filter(Boolean),

  store: {
    name: process.env.STORE_NAME ?? 'iPOS Takeaway',
    address: process.env.STORE_ADDRESS ?? '1 High Street, London',
    postcode: process.env.STORE_POSTCODE ?? 'SW1A 1AA',
    phone: process.env.STORE_PHONE ?? '020 7946 0000',
    lat: Number(process.env.SHOP_LAT ?? 51.5014),
    lng: Number(process.env.SHOP_LNG ?? -0.1419),
    maxDeliveryMiles: Number(process.env.MAX_DELIVERY_MILES ?? 5.0),
    deliveryTiers: [
      { maxMiles: 1.5, fee: 1.5, minOrder: 10.0, estimatedMinutes: 25 },
      { maxMiles: 3.0, fee: 2.5, minOrder: 12.0, estimatedMinutes: 35 },
      { maxMiles: 5.0, fee: 3.5, minOrder: 15.0, estimatedMinutes: 45 },
    ] as DeliveryTier[],
  },

  supabase: {
    url: process.env.SUPABASE_URL ?? '',
    serviceRoleKey: process.env.SUPABASE_SERVICE_ROLE_KEY ?? '',
    get isConfigured(): boolean {
      return Boolean(this.url && this.serviceRoleKey);
    },
  },

  stripe: {
    secretKey: process.env.STRIPE_SECRET_KEY ?? '',
    publishableKey: process.env.STRIPE_PUBLISHABLE_KEY ?? '',
    webhookSecret: process.env.STRIPE_WEBHOOK_SECRET ?? '',
    get isConfigured(): boolean {
      return Boolean(this.secretKey);
    },
  },

  addressLookup: {
    // Optional: set GETADDRESS_API_KEY for full Royal Mail PAF house-by-house lookup.
    // When unset, falls back automatically to free postcodes.io + OpenStreetMap Nominatim street lookup.
    getAddressApiKey: process.env.GETADDRESS_API_KEY ?? '',
  },

  twilio: {
    accountSid: process.env.TWILIO_ACCOUNT_SID ?? '',
    authToken: process.env.TWILIO_AUTH_TOKEN ?? '',
    fromNumber: process.env.TWILIO_FROM_NUMBER ?? '',
    whatsappFrom: process.env.TWILIO_WHATSAPP_FROM ?? '',
    get isConfigured(): boolean {
      return Boolean(this.accountSid && this.authToken && (this.fromNumber || this.whatsappFrom));
    },
  },
};
