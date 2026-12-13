// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { showBuiltPage } from '~/test/page-markup';
import { mountApiHealth } from './api-health-controller';

let stop = () => {};

beforeEach(() => showBuiltPage('api-health'));
afterEach(() => { stop(); vi.restoreAllMocks(); document.body.replaceChildren(); });

describe('service health controller', () => {
  it('probes WebApi and IdentityApi liveness and readiness endpoints and surfaces each status', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(async input => {
      const url = String(input);
      if (url.endsWith(':5100/healthz')) return new Response('ok', { status: 200 });
      if (url.endsWith(':5100/readyz')) return new Response('not ready', { status: 503 });
      if (url.endsWith(':5200/healthz')) return new Response('ok', { status: 200 });
      throw new TypeError('connection refused');
    });

    const root = document.querySelector<HTMLElement>('[data-api-health]')!;
    stop = mountApiHealth(root);

    await vi.waitFor(() => expect(root.querySelector('[data-checks-summary]')?.textContent).toContain('2 of 4 checks healthy'));
    expect(root.querySelector('[data-check="WebApi:healthz"] [data-check-label]')?.textContent).toBe('Healthy');
    expect(root.querySelector('[data-check="WebApi:readyz"] [data-check-label]')?.textContent).toBe('Unavailable');
    expect(root.querySelector('[data-check="IdentityApi:readyz"] [data-check-label]')?.textContent).toBe('Unreachable');
    expect(root.querySelector('[data-checks]')?.getAttribute('aria-busy')).toBe('false');
  });
});
