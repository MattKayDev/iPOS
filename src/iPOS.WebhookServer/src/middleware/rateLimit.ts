import { Request, Response, NextFunction } from 'express';

interface RateBucket {
  count: number;
  resetAt: number;
}

/**
 * Zero-dependency in-memory fixed-window rate limiter for Express API routes.
 * Includes periodic cleanup so long-running Hostinger processes never accumulate stale IP entries.
 */
export function createRateLimiter(options: {
  windowMs: number;
  maxRequests: number;
  message?: string;
}) {
  const buckets = new Map<string, RateBucket>();
  const { windowMs, maxRequests } = options;
  const message = options.message ?? 'Too many requests. Please slow down and try again shortly.';

  const cleanup = setInterval(() => {
    const now = Date.now();
    for (const [key, bucket] of buckets) {
      if (bucket.resetAt <= now) {
        buckets.delete(key);
      }
    }
  }, Math.max(windowMs, 60_000));
  cleanup.unref();

  return (req: Request, res: Response, next: NextFunction): void => {
    const ip = req.ip || req.socket.remoteAddress || 'unknown';
    const now = Date.now();
    let bucket = buckets.get(ip);

    if (!bucket || bucket.resetAt <= now) {
      bucket = { count: 1, resetAt: now + windowMs };
      buckets.set(ip, bucket);
      next();
      return;
    }

    bucket.count += 1;
    if (bucket.count > maxRequests) {
      const retrySec = Math.max(1, Math.ceil((bucket.resetAt - now) / 1000));
      res.setHeader('Retry-After', String(retrySec));
      res.status(429).json({ error: message });
      return;
    }

    next();
  };
}
