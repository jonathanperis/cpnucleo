const PUBLIC_WEB_ORIGIN = 'https://app-cpnucleo.jonathanperis.dev';
const PUBLIC_IDENTITY_API_ISSUER = 'https://identity-cpnucleo.jonathanperis.dev';
const PUBLIC_WEBAPI_BASE_URL = 'https://api-cpnucleo.jonathanperis.dev/api';
const PUBLIC_IDENTITY_API_BASE_URL = 'https://identity-cpnucleo.jonathanperis.dev/api';
const LOCAL_WEBAPI_BASE_URL = 'http://localhost:5100/api';
const LOCAL_IDENTITY_API_BASE_URL = 'http://localhost:5200/api';

const localhostServicePattern = /^https?:\/\/(localhost|127\.0\.0\.1|\[::1\])(?::\d+)?/i;

const browserOrigin = () => {
  if (typeof window === 'undefined') return undefined;
  return window.location.origin;
};

export const resolveBrowserServiceUrl = (candidate: string | undefined, fallback: string, origin = browserOrigin()): string => {
  if (!candidate) return fallback;
  if (origin === PUBLIC_WEB_ORIGIN && localhostServicePattern.test(candidate)) return fallback;
  return candidate;
};

const defaultServiceUrl = (localFallback: string, productionFallback: string, origin = browserOrigin()) =>
  origin === PUBLIC_WEB_ORIGIN ? productionFallback : localFallback;

export const WEBAPI_BASE_URL = resolveBrowserServiceUrl(
  import.meta.env.PUBLIC_WEBAPI_BASE_URL,
  defaultServiceUrl(LOCAL_WEBAPI_BASE_URL, PUBLIC_WEBAPI_BASE_URL),
);
export const IDENTITY_API_BASE_URL = resolveBrowserServiceUrl(
  import.meta.env.PUBLIC_IDENTITY_API_BASE_URL,
  defaultServiceUrl(LOCAL_IDENTITY_API_BASE_URL, PUBLIC_IDENTITY_API_BASE_URL),
);
export const IDENTITY_API_ISSUER = resolveBrowserServiceUrl(
  import.meta.env.PUBLIC_IDENTITY_API_ISSUER,
  PUBLIC_IDENTITY_API_ISSUER,
);

export interface DemoCredentials {
  login: string;
  password: string;
}

export const resolveDemoCredentials = (
  login: string | undefined,
  password: string | undefined,
): DemoCredentials | null => {
  const trimmedLogin = login?.trim() ?? '';
  if (!trimmedLogin || !password || !password.trim()) return null;
  return { login: trimmedLogin, password };
};

export const DEMO_CREDENTIALS: DemoCredentials | null = resolveDemoCredentials(
  import.meta.env.PUBLIC_DEMO_LOGIN,
  import.meta.env.PUBLIC_DEMO_PASSWORD,
);

export const withoutApiSuffix = (baseUrl: string) => baseUrl.replace(/\/api\/?$/, '');
