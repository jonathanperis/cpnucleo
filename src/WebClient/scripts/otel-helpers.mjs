const knownRoutes = new Set([
  '/',
  '/healthz',
  '/favicon.svg',
  '/account/',
  '/api-health/',
  '/appointments/',
  '/assignment-impediments/',
  '/assignment-types/',
  '/assignments/',
  '/assignments/view/',
  '/board/',
  '/calendar/',
  '/impediments/',
  '/login/',
  '/organizations/',
  '/projects/',
  '/projects/view/',
  '/signin-callback/',
  '/user-assignments/',
  '/user-projects/',
  '/users/',
  '/workflows/',
]);

const knownMethods = new Set(['GET', 'HEAD', 'POST', 'PUT', 'PATCH', 'DELETE', 'OPTIONS']);

/** Extracts the URL path without query parameters so OIDC codes/authRequest never hit logs. */
export const requestPath = (url) => url?.split('?')[0] || '/';

/** Normalizes request methods to bounded cardinality values for Prometheus/OTel metrics. */
export const metricMethod = (method) => {
  const upper = (method ?? 'GET').toUpperCase();
  return knownMethods.has(upper) ? upper : 'OTHER';
};

/** Maps arbitrary paths (e.g. 404 scanner probes) to a bounded set of metric labels. */
export const metricRoute = (urlPath) => {
  if (urlPath.startsWith('/_astro/')) return '/_astro/*';
  if (knownRoutes.has(urlPath)) return urlPath;
  const withSlash = urlPath.endsWith('/') ? urlPath : `${urlPath}/`;
  if (knownRoutes.has(withSlash)) return withSlash;
  return 'other';
};
