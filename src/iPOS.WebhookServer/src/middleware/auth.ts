import { Request, Response, NextFunction } from 'express';
import { config } from '../config';
import { getSupabaseAdmin } from '../lib/supabase';

/**
 * Verifies a Supabase Auth Bearer JWT and checks that the authenticated user's
 * `public.profiles.role` matches one of `allowedRoles`.
 *
 * In local Demo Mode (when Supabase is not configured), requests pass through
 * so local development and demo testing continue working without keys.
 */
export function requireSupabaseRole(allowedRoles: readonly string[]) {
  return async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    const supabase = getSupabaseAdmin();
    if (!config.supabase.isConfigured || !supabase) {
      next();
      return;
    }

    const header = req.headers.authorization;
    if (!header || !header.startsWith('Bearer ')) {
      res.status(401).json({ error: 'Authentication required. Missing Bearer token.' });
      return;
    }

    const token = header.slice('Bearer '.length).trim();
    if (!token) {
      res.status(401).json({ error: 'Authentication required. Empty Bearer token.' });
      return;
    }

    try {
      const { data: userData, error: userErr } = await supabase.auth.getUser(token);
      if (userErr || !userData?.user) {
        res.status(401).json({ error: 'Invalid or expired authentication token.' });
        return;
      }

      const { data: profile, error: profErr } = await supabase
        .from('profiles')
        .select('role')
        .eq('id', userData.user.id)
        .maybeSingle();

      const role = profile?.role ?? 'customer';
      if (profErr || !allowedRoles.includes(role)) {
        res.status(403).json({ error: 'Insufficient permissions for this operation.' });
        return;
      }

      next();
    } catch (err) {
      console.error('[auth] Token verification error:', err);
      res.status(401).json({ error: 'Token verification failed.' });
    }
  };
}
