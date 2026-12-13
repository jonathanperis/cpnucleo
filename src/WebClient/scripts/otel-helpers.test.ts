import { describe, expect, it } from 'vitest';
import { metricMethod, metricRoute, requestPath } from './otel-helpers.mjs';

describe('preview OpenTelemetry helpers', () => {
  it('strips query parameters so OIDC codes and authRequest identifiers never enter logs', () => {
    expect(requestPath('/signin-callback/?code=secret-code&state=abc')).toBe('/signin-callback/');
    expect(requestPath('/login/?authRequest=xyz')).toBe('/login/');
    expect(requestPath(undefined)).toBe('/');
  });

  it('bounds metric route and method cardinality', () => {
    expect(metricRoute('/projects/')).toBe('/projects/');
    expect(metricRoute('/projects')).toBe('/projects/');
    expect(metricRoute('/_astro/chunk.1234.js')).toBe('/_astro/*');
    expect(metricRoute('/wp-login.php')).toBe('other');
    expect(metricMethod('get')).toBe('GET');
    expect(metricMethod('PROPFIND')).toBe('OTHER');
  });
});
