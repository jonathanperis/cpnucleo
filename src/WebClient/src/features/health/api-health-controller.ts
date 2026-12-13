import { IDENTITY_API_BASE_URL, WEBAPI_BASE_URL, withoutApiSuffix } from '~/lib/config';

const tones = { checking: 'text-subtle', healthy: 'text-success', unavailable: 'text-warning', unreachable: 'text-danger' } as const;
const PROBE_TIMEOUT_MS = 10_000;

export const mountApiHealth = (root: HTMLElement): (() => void) => {
  const query = <T extends Element>(selector: string) => root.querySelector<T>(selector)!;
  // Resolved in the browser: config swaps local URLs for the public ones on the deployed origin.
  const origins: Record<string, string> = {
    WebApi: withoutApiSuffix(WEBAPI_BASE_URL),
    IdentityApi: withoutApiSuffix(IDENTITY_API_BASE_URL),
  };
  for (const element of root.querySelectorAll<HTMLElement>('[data-service-origin]')) {
    element.textContent = origins[element.dataset.serviceOrigin!] ?? '';
  }

  const button = query<HTMLButtonElement>('[data-run-checks]');
  const results = query<HTMLElement>('[data-checks]');
  const summary = query<HTMLElement>('[data-checks-summary]');
  const rows = [...root.querySelectorAll<HTMLElement>('[data-check]')];
  const lifetime = new AbortController();
  let currentRun = new AbortController();

  const show = (row: HTMLElement, tone: keyof typeof tones, label: string, meta: string) => {
    row.querySelector('.status-dot')!.className = `status-dot ${tones[tone]}`;
    row.querySelector<HTMLElement>('[data-check-label]')!.textContent = label;
    row.querySelector<HTMLElement>('[data-check-meta]')!.textContent = meta;
  };

  const probe = async (row: HTMLElement, signal: AbortSignal) => {
    show(row, 'checking', 'Checking…', '');
    const started = performance.now();
    const requestSignal = AbortSignal.any ? AbortSignal.any([signal, AbortSignal.timeout(PROBE_TIMEOUT_MS)]) : signal;
    try {
      const response = await fetch(`${origins[row.dataset.service!]}/${row.dataset.path}`, {
        cache: 'no-store',
        signal: requestSignal,
      });
      if (signal.aborted) return false;
      const elapsed = Math.round(performance.now() - started);
      show(row, response.ok ? 'healthy' : 'unavailable', response.ok ? 'Healthy' : 'Unavailable', `HTTP ${response.status} · ${elapsed} ms`);
      return response.ok;
    } catch {
      if (signal.aborted) return false;
      show(row, 'unreachable', 'Unreachable', 'No response');
      return false;
    }
  };

  const run = async () => {
    currentRun.abort();
    currentRun = new AbortController();
    const signal = currentRun.signal;
    button.disabled = true;
    results.setAttribute('aria-busy', 'true');
    summary.textContent = 'Checking services…';
    const outcomes = await Promise.all(rows.map(row => probe(row, signal)));
    if (signal.aborted || lifetime.signal.aborted) return;
    const healthy = outcomes.filter(Boolean).length;
    summary.textContent = `${healthy} of ${outcomes.length} checks healthy · last run ${new Date().toLocaleTimeString()}`;
    button.disabled = false;
    results.setAttribute('aria-busy', 'false');
  };

  button.addEventListener('click', () => void run(), { signal: lifetime.signal });
  void run();

  return () => {
    lifetime.abort();
    currentRun.abort();
  };
};
