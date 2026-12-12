import { Router, Request, Response } from 'express';
import { z } from 'zod';
import { normalizeUkPostcode } from './delivery';

const router = Router();

const geocodeSchema = z.object({
  postcode: z.string().min(5).max(12),
});

/**
 * POST /api/marketplace/geocode
 * Resolves a UK postcode to lat/lng + town via postcodes.io for live marketplace distance ranking.
 */
router.post('/geocode', async (req: Request, res: Response) => {
  const parsed = geocodeSchema.safeParse(req.body);
  if (!parsed.success) {
    res.status(400).json({ found: false, message: 'Please enter a valid UK postcode.' });
    return;
  }

  const normalized = normalizeUkPostcode(parsed.data.postcode);
  if (!normalized) {
    res.status(200).json({ found: false, normalizedPostcode: parsed.data.postcode.toUpperCase(), message: 'Invalid UK postcode format.' });
    return;
  }

  try {
    const compact = encodeURIComponent(normalized.replace(/\s+/g, ''));
    const pcRes = await fetch(`https://api.postcodes.io/postcodes/${compact}`, {
      signal: AbortSignal.timeout(4000),
    });

    if (pcRes.status === 404) {
      res.json({ found: false, normalizedPostcode: normalized, message: `Postcode ${normalized} was not found.` });
      return;
    }

    if (pcRes.ok) {
      const data = (await pcRes.json()) as {
        result?: { latitude?: number; longitude?: number; admin_district?: string };
      };
      if (typeof data.result?.latitude === 'number' && typeof data.result?.longitude === 'number') {
        res.json({
          found: true,
          normalizedPostcode: normalized,
          latitude: data.result.latitude,
          longitude: data.result.longitude,
          town: data.result.admin_district ?? '',
        });
        return;
      }
    }
  } catch (err) {
    console.warn('[marketplace] postcodes.io geocode failed:', err);
  }

  res.json({ found: false, normalizedPostcode: normalized, message: 'Postcode lookup temporarily unavailable.' });
});

/**
 * GET /api/marketplace/fsa-rating?name=...&postcode=...
 * Queries the official free UK Food Standards Agency (FSA) API for a takeaway's 0-5 Food Hygiene Rating.
 */
router.get('/fsa-rating', async (req: Request, res: Response) => {
  const name = String(req.query.name ?? '').trim();
  const postcode = String(req.query.postcode ?? '').trim();

  if (!name && !postcode) {
    res.status(400).json({ found: false, message: 'Provide business name or UK postcode.' });
    return;
  }

  try {
    const params = new URLSearchParams({ pageSize: '5' });
    if (name) params.set('name', name);
    if (postcode) params.set('address', postcode);

    const fsaRes = await fetch(
      `https://api.ratings.food.gov.uk/Establishments?${params.toString()}`,
      {
        headers: {
          'x-api-version': '2',
          Accept: 'application/json',
        },
        signal: AbortSignal.timeout(5000),
      }
    );

    if (fsaRes.ok) {
      const data = (await fsaRes.json()) as {
        establishments?: Array<{
          BusinessName?: string;
          RatingValue?: string;
          RatingDate?: string;
          LocalAuthorityName?: string;
        }>;
      };

      const match = (data.establishments ?? []).find(
        (e) => e.RatingValue && /^[0-5]$/.test(e.RatingValue)
      );

      if (match) {
        res.json({
          found: true,
          businessName: match.BusinessName ?? name,
          rating: Number(match.RatingValue),
          ratingDate: match.RatingDate ? match.RatingDate.slice(0, 10) : '',
          authorityName: match.LocalAuthorityName ?? '',
          message: `Verified UK FSA Hygiene Rating: ${match.RatingValue}/5 (${match.LocalAuthorityName ?? 'UK FSA'})`,
        });
        return;
      }
    }
  } catch (err) {
    console.warn('[marketplace] FSA rating lookup failed:', err);
  }

  res.json({
    found: false,
    businessName: name,
    rating: 5,
    ratingDate: '',
    authorityName: '',
    message: 'No exact UK FSA record matched that name/postcode — you can set the rating manually.',
  });
});

export default router;
