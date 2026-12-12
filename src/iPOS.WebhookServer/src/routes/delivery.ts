import { Router, Request, Response } from 'express';
import { z } from 'zod';
import { config } from '../config';

const router = Router();

const UK_POSTCODE_REGEX = /^([A-Z]{1,2}\d[A-Z\d]?)\s*(\d[A-Z]{2})$/i;

export interface DeliveryQuoteResult {
  deliverable: boolean;
  normalizedPostcode: string;
  distanceMiles: number;
  deliveryFee: number;
  minimumOrderAmount: number;
  estimatedMinutes: number;
  message?: string;
}

const quoteRequestSchema = z.object({
  postcode: z.string().min(5, 'Please enter a valid UK postcode').max(12),
  shopPostcode: z.string().max(12).nullish(),
  maxDeliveryMiles: z.number().min(0.5).max(50).nullish(),
});

const coordsCache = new Map<string, { lat: number; lng: number }>();

async function resolvePostcodeCoords(normalizedPostcode: string): Promise<{ lat: number; lng: number } | null> {
  const cached = coordsCache.get(normalizedPostcode);
  if (cached) return cached;

  try {
    const encoded = encodeURIComponent(normalizedPostcode.replace(/\s+/g, ''));
    const res = await fetch(`https://api.postcodes.io/postcodes/${encoded}`, {
      signal: AbortSignal.timeout(4000),
    });
    if (!res.ok) return null;
    const payload = (await res.json()) as {
      result?: { latitude?: number; longitude?: number };
    };
    if (typeof payload.result?.latitude === 'number' && typeof payload.result?.longitude === 'number') {
      const coords = { lat: payload.result.latitude, lng: payload.result.longitude };
      if (coordsCache.size > 500) coordsCache.clear();
      coordsCache.set(normalizedPostcode, coords);
      return coords;
    }
  } catch (err) {
    console.warn('[delivery] postcodes.io coords lookup failed:', err);
  }
  return null;
}

export function normalizeUkPostcode(raw: string): string | null {
  const cleaned = raw.trim().toUpperCase();
  const match = UK_POSTCODE_REGEX.exec(cleaned);
  if (!match) return null;
  return `${match[1]} ${match[2]}`;
}

export function haversineMiles(
  lat1: number,
  lon1: number,
  lat2: number,
  lon2: number
): number {
  const toRad = (deg: number) => (deg * Math.PI) / 180;
  const R = 3958.8; // Earth radius in miles
  const dLat = toRad(lat2 - lat1);
  const dLon = toRad(lon2 - lon1);
  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRad(lat1)) * Math.cos(toRad(lat2)) * Math.sin(dLon / 2) ** 2;
  const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
  return Math.round(R * c * 100) / 100;
}

export async function calculateDeliveryQuote(
  rawPostcode: string,
  rawShopPostcode?: string,
  customMaxMiles?: number
): Promise<DeliveryQuoteResult> {
  const normalized = normalizeUkPostcode(rawPostcode);
  if (!normalized) {
    return {
      deliverable: false,
      normalizedPostcode: rawPostcode.trim().toUpperCase(),
      distanceMiles: 0,
      deliveryFee: 0,
      minimumOrderAmount: 0,
      estimatedMinutes: 0,
      message: 'Invalid UK postcode format (e.g., SW1A 1AA).',
    };
  }

  let lat: number | null = null;
  let lng: number | null = null;

  // Resolve shop base coordinates from saved shopPostcode when provided
  let shopLat = config.store.lat;
  let shopLng = config.store.lng;
  const maxMiles = customMaxMiles ?? config.store.maxDeliveryMiles;

  if (rawShopPostcode) {
    const normShop = normalizeUkPostcode(rawShopPostcode);
    if (normShop) {
      const shopCoords = await resolvePostcodeCoords(normShop);
      if (shopCoords) {
        shopLat = shopCoords.lat;
        shopLng = shopCoords.lng;
      }
    }
  }

  try {
    const encoded = encodeURIComponent(normalized.replace(/\s+/g, ''));
    const res = await fetch(`https://api.postcodes.io/postcodes/${encoded}`, {
      signal: AbortSignal.timeout(4000),
    });

    if (res.status === 404) {
      return {
        deliverable: false,
        normalizedPostcode: normalized,
        distanceMiles: 0,
        deliveryFee: 0,
        minimumOrderAmount: 0,
        estimatedMinutes: 0,
        message: `Postcode ${normalized} was not found.`,
      };
    }

    if (res.ok) {
      const payload = (await res.json()) as {
        status: number;
        result?: { latitude?: number; longitude?: number };
      };
      if (
        typeof payload.result?.latitude === 'number' &&
        typeof payload.result?.longitude === 'number'
      ) {
        lat = payload.result.latitude;
        lng = payload.result.longitude;
      }
    }
  } catch (err) {
    console.warn('[delivery] postcodes.io lookup failed, using demo fallback:', err);
  }

  // Offline / Demo fallback when postcodes.io is unreachable
  if (lat === null || lng === null) {
    const fallbackTier = config.store.deliveryTiers[0];
    return {
      deliverable: true,
      normalizedPostcode: normalized,
      distanceMiles: 1.2,
      deliveryFee: fallbackTier.fee,
      minimumOrderAmount: fallbackTier.minOrder,
      estimatedMinutes: fallbackTier.estimatedMinutes,
      message: `Estimated delivery to ${normalized} (offline quote).`,
    };
  }

  const distanceMiles = haversineMiles(shopLat, shopLng, lat, lng);

  if (distanceMiles > maxMiles) {
    return {
      deliverable: false,
      normalizedPostcode: normalized,
      distanceMiles,
      deliveryFee: 0,
      minimumOrderAmount: 0,
      estimatedMinutes: 0,
      message: `Sorry, ${normalized} is ${distanceMiles.toFixed(1)} miles away (outside our ${maxMiles}-mile delivery radius). Collection is available!`,
    };
  }

  const tier =
    config.store.deliveryTiers.find((t) => distanceMiles <= t.maxMiles) ??
    config.store.deliveryTiers[config.store.deliveryTiers.length - 1];

  return {
    deliverable: true,
    normalizedPostcode: normalized,
    distanceMiles,
    deliveryFee: tier.fee,
    minimumOrderAmount: tier.minOrder,
    estimatedMinutes: tier.estimatedMinutes,
    message: `We deliver to ${normalized} (${distanceMiles.toFixed(1)} miles away).`,
  };
}

export interface AddressLookupResult {
  found: boolean;
  normalizedPostcode: string;
  town: string;
  locality: string;
  streets: string[];
  source: string;
  message?: string;
}

const addressCache = new Map<string, AddressLookupResult>();
const inFlightLookups = new Map<string, Promise<AddressLookupResult>>();

async function lookupStreetsByPostcode(rawPostcode: string): Promise<AddressLookupResult> {
  const normalized = normalizeUkPostcode(rawPostcode);
  if (!normalized) {
    return {
      found: false,
      normalizedPostcode: rawPostcode.trim().toUpperCase(),
      town: '',
      locality: '',
      streets: [],
      source: 'validation',
      message: 'Please enter a valid UK postcode (e.g. SW1A 1AA or WA5 0NL).',
    };
  }

  const cached = addressCache.get(normalized);
  if (cached) return cached;

  const existingPromise = inFlightLookups.get(normalized);
  if (existingPromise) return existingPromise;

  const lookupPromise = executeStreetLookup(normalized).finally(() => {
    inFlightLookups.delete(normalized);
  });
  inFlightLookups.set(normalized, lookupPromise);
  return lookupPromise;
}

async function executeStreetLookup(normalized: string): Promise<AddressLookupResult> {

  const compact = normalized.replace(/\s+/g, '');

  // 1. Optional commercial Royal Mail PAF lookup via getAddress.io if configured
  if (config.addressLookup.getAddressApiKey) {
    try {
      const url = `https://api.getAddress.io/find/${encodeURIComponent(compact)}?api-key=${encodeURIComponent(config.addressLookup.getAddressApiKey)}&expand=true`;
      const res = await fetch(url, { signal: AbortSignal.timeout(5000) });
      if (res.ok) {
        const data = (await res.json()) as {
          addresses?: Array<{
            formatted_address?: string[];
            thoroughfare?: string;
            town_or_city?: string;
            locality?: string;
          }>;
        };
        const streets = new Set<string>();
        let town = '';
        let locality = '';
        for (const addr of data.addresses ?? []) {
          if (!town && addr.town_or_city) town = addr.town_or_city;
          if (!locality && addr.locality) locality = addr.locality;
          const formatted = (addr.formatted_address ?? []).filter(Boolean).join(', ');
          if (formatted) streets.add(formatted);
          else if (addr.thoroughfare) streets.add(addr.thoroughfare);
        }
        if (streets.size > 0) {
          const result: AddressLookupResult = {
            found: true,
            normalizedPostcode: normalized,
            town,
            locality,
            streets: Array.from(streets),
            source: 'getaddress',
            message: `Found ${streets.size} address(es) for ${normalized}.`,
          };
          addressCache.set(normalized, result);
          return result;
        }
      }
    } catch (err) {
      console.warn('[delivery] getAddress.io lookup failed, falling back to OSM:', err);
    }
  }

  // 2. Free UK lookup: postcodes.io (lat/lng + district/parish) + OpenStreetMap Nominatim (street names)
  let lat: number | null = null;
  let lng: number | null = null;
  let town = '';
  let locality = '';

  try {
    const pcRes = await fetch(`https://api.postcodes.io/postcodes/${encodeURIComponent(compact)}`, {
      signal: AbortSignal.timeout(4000),
    });
    if (pcRes.status === 404) {
      return {
        found: false,
        normalizedPostcode: normalized,
        town: '',
        locality: '',
        streets: [],
        source: 'postcodes.io',
        message: `Postcode ${normalized} was not found.`,
      };
    }
    if (pcRes.ok) {
      const pcData = (await pcRes.json()) as {
        result?: {
          latitude?: number;
          longitude?: number;
          admin_district?: string;
          parish?: string;
          admin_ward?: string;
        };
      };
      lat = pcData.result?.latitude ?? null;
      lng = pcData.result?.longitude ?? null;
      town = pcData.result?.admin_district ?? '';
      locality = pcData.result?.admin_ward ?? pcData.result?.parish ?? '';
    }
  } catch (err) {
    console.warn('[delivery] postcodes.io lookup failed:', err);
  }

  const streets = new Set<string>();
  const osmHeaders = {
    'User-Agent': 'iPOS-v2/2.0 (takeaway-pos-postcode-lookup)',
    Accept: 'application/json',
  };

  // Query Nominatim reverse at exact postcode centroid (most reliable for exact UK street name)
  if (lat !== null && lng !== null) {
    try {
      const revUrl = `https://nominatim.openstreetmap.org/reverse?lat=${lat}&lon=${lng}&zoom=17&format=jsonv2&addressdetails=1`;
      const revRes = await fetch(revUrl, { headers: osmHeaders, signal: AbortSignal.timeout(4500) });
      if (revRes.ok) {
        const revData = (await revRes.json()) as {
          address?: {
            road?: string;
            pedestrian?: string;
            footway?: string;
            residential?: string;
            suburb?: string;
            neighbourhood?: string;
            city?: string;
            town?: string;
            village?: string;
          };
        };
        const a = revData.address;
        const primaryRoad = a?.road ?? a?.pedestrian ?? a?.residential ?? a?.footway;
        if (primaryRoad) {
          const area = a?.suburb ?? a?.neighbourhood ?? locality;
          const city = a?.town ?? a?.city ?? a?.village ?? town;
          const formatted = [primaryRoad, area && area !== city ? area : '', city]
            .filter(Boolean)
            .join(', ');
          streets.add(formatted);
        }
        if (!town) town = a?.town ?? a?.city ?? a?.village ?? '';
        if (!locality) locality = a?.suburb ?? a?.neighbourhood ?? '';
      }
    } catch (err) {
      console.warn('[delivery] Nominatim reverse lookup failed:', err);
    }
  }

  // Also query Nominatim search by postcode to capture additional nearby streets sharing the postcode
  try {
    const searchUrl = `https://nominatim.openstreetmap.org/search?postalcode=${encodeURIComponent(normalized)}&countrycodes=gb&format=jsonv2&addressdetails=1&limit=8`;
    const sRes = await fetch(searchUrl, { headers: osmHeaders, signal: AbortSignal.timeout(4500) });
    if (sRes.ok) {
      const items = (await sRes.json()) as Array<{
        address?: {
          road?: string;
          pedestrian?: string;
          suburb?: string;
          city?: string;
          town?: string;
          village?: string;
        };
      }>;
      for (const item of items) {
        const road = item.address?.road ?? item.address?.pedestrian;
        if (road) {
          const area = item.address?.suburb ?? locality;
          const city = item.address?.town ?? item.address?.city ?? item.address?.village ?? town;
          const formatted = [road, area && area !== city ? area : '', city]
            .filter(Boolean)
            .join(', ');
          streets.add(formatted);
        }
      }
    }
  } catch (err) {
    console.warn('[delivery] Nominatim search lookup failed:', err);
  }

  // Fallback to locality + town if OSM returned no road name
  if (streets.size === 0 && (locality || town)) {
    streets.add([locality, town].filter(Boolean).join(', '));
  }

  const list = Array.from(streets);
  const result: AddressLookupResult = {
    found: list.length > 0,
    normalizedPostcode: normalized,
    town,
    locality,
    streets: list,
    source: 'openstreetmap',
    message:
      list.length > 0
        ? `Found ${list.length} street suggestion(s) for ${normalized}.`
        : `No street names found for ${normalized}. Please enter your street manually.`,
  };

  if (addressCache.size > 500) {
    addressCache.clear();
  }
  addressCache.set(normalized, result);
  return result;
}

router.post('/quote', async (req: Request, res: Response) => {
  const parsed = quoteRequestSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({
      deliverable: false,
      message: parsed.error.issues[0]?.message ?? 'Invalid postcode request.',
    });
    return;
  }

  const quote = await calculateDeliveryQuote(
    parsed.data.postcode,
    parsed.data.shopPostcode ?? undefined,
    parsed.data.maxDeliveryMiles ?? undefined
  );
  res.json(quote);
});

router.get('/lookup/:postcode', async (req: Request, res: Response) => {
  const raw = String(req.params.postcode ?? '');
  const result = await lookupStreetsByPostcode(raw);
  res.json(result);
});

router.post('/lookup', async (req: Request, res: Response) => {
  const parsed = quoteRequestSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({
      found: false,
      streets: [],
      message: parsed.error.issues[0]?.message ?? 'Invalid postcode request.',
    });
    return;
  }

  const result = await lookupStreetsByPostcode(parsed.data.postcode);
  res.json(result);
});

export default router;
