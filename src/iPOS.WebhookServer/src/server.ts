import path from 'path';
import fs from 'fs';
import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import compression from 'compression';
import { config } from './config';
import deliveryRoutes from './routes/delivery';
import stripeRoutes, { stripeWebhookHandler } from './routes/stripe';
import notificationRoutes from './routes/notifications';
import marketplaceRoutes from './routes/marketplace';
import { createRateLimiter } from './middleware/rateLimit';

const app = express();
app.set('trust proxy', 1);

// Security headers (CSP relaxed to allow Blazor WASM & Stripe Elements)
app.use(
  helmet({
    contentSecurityPolicy: false,
    crossOriginEmbedderPolicy: false,
  })
);

app.use(compression());

// CORS for local Blazor WASM dev server & custom domain
app.use(
  cors({
    origin: config.corsOrigins.length > 0 ? config.corsOrigins : true,
    credentials: true,
  })
);

// Build a single appRouter so it can be mounted at BOTH BASE_PATH (/iposv2) AND root (/)
// (handles both Hostinger proxies that preserve /iposv2 and proxies that strip it!)
const appRouter = express.Router();

// Stripe Webhook MUST receive raw Buffer body BEFORE express.json()
appRouter.post(
  '/api/webhooks/stripe',
  express.raw({ type: 'application/json' }),
  stripeWebhookHandler
);

// JSON parsing for standard API routes
appRouter.use(express.json({ limit: '1mb' }));

// Global JSON error handler (prevents HTML stack traces on malformed JSON or server errors)
appRouter.use((err: unknown, req: express.Request, res: express.Response, next: express.NextFunction) => {
  if (err instanceof SyntaxError && 'status' in err && (err as { status?: number }).status === 400) {
    res.status(400).json({ error: 'Invalid JSON payload.' });
    return;
  }
  if (err) {
    console.error('[iPOS.WebhookServer] Unhandled error:', err);
    if (req.path.includes('/api/')) {
      res.status(500).json({ error: 'Internal server error.' });
      return;
    }
  }
  next(err);
});

// Health & public runtime configuration endpoints
appRouter.get('/api/health', (_req, res) => {
  res.json({
    status: 'ok',
    service: 'iPOS.WebhookServer',
    basePath: config.basePath || '/',
    supabaseConfigured: config.supabase.isConfigured,
    stripeConfigured: config.stripe.isConfigured,
    demoMode: !config.supabase.isConfigured || !config.stripe.isConfigured,
    timestamp: new Date().toISOString(),
  });
});

appRouter.get('/api/config', (_req, res) => {
  res.json({
    storeName: config.store.name,
    storeAddress: config.store.address,
    storePostcode: config.store.postcode,
    storePhone: config.store.phone,
    maxDeliveryMiles: config.store.maxDeliveryMiles,
    stripePublishableKey: config.stripe.publishableKey,
    basePath: config.basePath || '/',
    demoMode: !config.supabase.isConfigured || !config.stripe.isConfigured,
  });
});

// Business API routes (protected by sliding-window rate limiter; webhooks & static assets exempt)
const apiRateLimiter = createRateLimiter({ windowMs: 60_000, maxRequests: 120 });
appRouter.use('/api/delivery', apiRateLimiter, deliveryRoutes);
appRouter.use('/api/notifications', apiRateLimiter, notificationRoutes);
appRouter.use('/api/marketplace', apiRateLimiter, marketplaceRoutes);
appRouter.use('/api', apiRateLimiter, stripeRoutes);

// Static Blazor WASM bundle serving (populated by publish into ./public)
const publicDir = path.resolve(__dirname, '..', 'public');
if (fs.existsSync(publicDir)) {
  appRouter.use(
    express.static(publicDir, {
      setHeaders: (res, filePath) => {
        if (filePath.endsWith('.wasm')) {
          res.setHeader('Content-Type', 'application/wasm');
        }
        if (filePath.includes('_framework')) {
          res.setHeader('Cache-Control', 'public, max-age=31536000, immutable');
        }
      },
    })
  );

  // SPA fallback to index.html for Blazor client-side routes (/marketplace, /pos, /kds, etc.)
  appRouter.get('*', (req, res, next) => {
    if (req.path.startsWith('/api/')) {
      next();
      return;
    }
    res.sendFile(path.join(publicDir, 'index.html'));
  });
}

// Mount at BASE_PATH (e.g. /iposv2) and redirect bare /iposv2 (no trailing slash) -> /iposv2/
if (config.basePath) {
  app.use((req, res, next) => {
    if (req.originalUrl === config.basePath) {
      res.redirect(301, `${config.basePath}/`);
      return;
    }
    next();
  });
  app.use(config.basePath, appRouter);
  app.get('/', (_req, res) => {
    res.redirect(302, `${config.basePath}/`);
  });
}

// Also mount at root so proxy setups that strip BASE_PATH continue to work seamlessly
app.use('/', appRouter);

app.listen(config.port, () => {
  console.log(
    `[iPOS.WebhookServer] Listening on port ${config.port} (${config.nodeEnv}) | BasePath=${config.basePath || '/'} | Supabase=${config.supabase.isConfigured} | Stripe=${config.stripe.isConfigured}`
  );
});
