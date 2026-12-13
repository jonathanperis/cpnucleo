import { readFileSync } from 'node:fs';
import { join } from 'node:path';

export const CSP_MANIFEST_FILE = 'csp-manifest.json';

// Keep these defaults identical to src/lib/config.ts (asserted by scripts/csp.test.ts).
export const DEFAULT_WEBAPI_BASE_URL = 'http://localhost:5100/api';
export const DEFAULT_IDENTITY_API_BASE_URL = 'http://localhost:5200/api';

const scriptHashPattern = /^'sha256-[A-Za-z0-9+/]+={0,2}'$/;

export const serviceOrigin = (value) => {
  const url = new URL(value);
  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    throw new Error(`Service URL must use http or https: ${value}`);
  }
  return url.origin;
};

/** Validates a manifest so a tampered file cannot inject extra directives into the header. */
export const validateCspManifest = (manifest) => {
  if (!manifest || !Array.isArray(manifest.connectSrc) || !Array.isArray(manifest.scriptHashes)) {
    throw new Error('CSP manifest must contain connectSrc and scriptHashes arrays.');
  }
  if (manifest.formAction !== undefined && !Array.isArray(manifest.formAction)) {
    throw new Error('CSP manifest formAction must be an array.');
  }
  for (const [directive, origins] of [['connect-src', manifest.connectSrc], ['form-action', manifest.formAction ?? []]]) {
    for (const origin of origins) {
      let valid = false;
      try { valid = typeof origin === 'string' && serviceOrigin(origin) === origin; } catch { valid = false; }
      if (!valid) throw new Error(`Invalid ${directive} origin: ${origin}`);
    }
  }
  for (const hash of manifest.scriptHashes) {
    if (typeof hash !== 'string' || !scriptHashPattern.test(hash)) throw new Error(`Invalid script hash: ${hash}`);
  }
  return manifest;
};

export const readCspManifest = (root) => {
  const path = join(root, CSP_MANIFEST_FILE);
  let content;
  try {
    content = readFileSync(path, 'utf8');
  } catch (error) {
    throw new Error(`Missing ${path}. Run "bun run build" before starting the preview server.`, { cause: error });
  }
  return validateCspManifest(JSON.parse(content));
};

/** @param {{ connectSrc: string[], formAction?: string[], scriptHashes: string[] }} sources */
export const buildContentSecurityPolicy = ({ connectSrc, formAction = [], scriptHashes }) => [
  "default-src 'self'",
  ['script-src', "'self'", ...scriptHashes].join(' '),
  "style-src 'self' 'unsafe-inline'",
  "img-src 'self' data:",
  ['connect-src', "'self'", ...connectSrc].join(' '),
  "object-src 'none'",
  "frame-ancestors 'none'",
  "base-uri 'self'",
  ['form-action', "'self'", ...formAction].join(' '),
].join('; ');

/**
 * Builds security headers for the preview server. HSTS is emitted only when serving TLS directly
 * (`hsts: true`) so plain HTTP local previews do not pin HTTPS on localhost.
 */
export const buildSecurityHeaders = (manifest, { hsts = false } = {}) => ({
  ...(hsts ? { 'Strict-Transport-Security': 'max-age=31536000; includeSubDomains' } : {}),
  'X-Content-Type-Options': 'nosniff',
  'X-Frame-Options': 'DENY',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Content-Security-Policy': buildContentSecurityPolicy(validateCspManifest(manifest)),
});
