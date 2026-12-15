import { getSessionClaims, type SessionClaims } from '~/lib/api/http-client';
import { resourceMetadata } from '~/lib/api/resource-metadata';
import type { ResourceKey } from '~/lib/api/types';
import { webApiClient } from '~/lib/api/webapi-client';

export interface HomeCountersOptions {
  /** Counts already known or in flight from another Home request (e.g. `workflows` from `loadMyWork`). */
  preloadedCounts?: Partial<Record<ResourceKey, number | Promise<number | undefined>>>;
  /** Max concurrent counter requests so background counts do not flood the API. */
  concurrency?: number;
}

const awaitOrAbort = <T>(promise: Promise<T>, signal: AbortSignal): Promise<T | undefined> => {
  if (signal.aborted) return Promise.resolve(undefined);
  return new Promise<T | undefined>(resolve => {
    const onAbort = () => resolve(undefined);
    signal.addEventListener('abort', onAbort, { once: true });
    promise.then(
      value => { signal.removeEventListener('abort', onAbort); resolve(value); },
      () => { signal.removeEventListener('abort', onAbort); resolve(undefined); },
    );
  });
};

/**
 * Loads one count per work area. The individual badges are not live regions (eleven competing
 * announcements); a single polite status summarizes the result once every count has settled.
 */
export const loadHomeCounters = async (
  root: HTMLElement,
  signal: AbortSignal,
  session: SessionClaims | null = getSessionClaims(),
  { preloadedCounts = {}, concurrency = 4 }: HomeCountersOptions = {},
) => {
  let unavailable = 0;
  const pending: typeof resourceMetadata[number][] = [];
  const promised: Promise<void>[] = [];

  const fetchCounter = async (resource: typeof resourceMetadata[number], element: HTMLElement) => {
    try {
      const result = await webApiClient.list(resource.key, 1, 1, signal);
      if (!signal.aborted) element.textContent = String(result.totalCount ?? 0);
    } catch {
      if (signal.aborted) return;
      unavailable += 1;
      element.textContent = 'Unavailable';
    }
  };

  for (const resource of resourceMetadata) {
    const element = root.querySelector<HTMLElement>(`[data-count="${resource.key}"]`);
    if (!element) continue;
    if (resource.access.adminRead && !session?.isAdmin) {
      element.textContent = 'Admin only';
      continue;
    }
    const preloaded = preloadedCounts[resource.key];
    if (typeof preloaded === 'number') {
      element.textContent = String(preloaded);
      continue;
    }
    if (preloaded !== undefined) {
      promised.push((async () => {
        const resolved = await awaitOrAbort(preloaded, signal);
        if (signal.aborted) return;
        if (resolved !== undefined) {
          element.textContent = String(resolved);
          return;
        }
        await fetchCounter(resource, element);
      })());
      continue;
    }
    pending.push(resource);
  }

  let cursor = 0;
  const worker = async () => {
    while (cursor < pending.length && !signal.aborted) {
      const resource = pending[cursor++];
      const element = root.querySelector<HTMLElement>(`[data-count="${resource.key}"]`);
      if (!element) continue;
      await fetchCounter(resource, element);
    }
  };

  await Promise.all([
    ...Array.from({ length: Math.min(Math.max(1, concurrency), pending.length) }, worker),
    ...promised,
  ]);

  if (signal.aborted) return;
  root.querySelector('[data-work-areas]')?.setAttribute('aria-busy', 'false');
  const summary = root.querySelector<HTMLElement>('[data-home-summary]');
  if (summary) {
    summary.textContent = unavailable === 0
      ? `Record counts loaded for ${resourceMetadata.length} work areas.`
      : `Record counts loaded; ${unavailable} of ${resourceMetadata.length} work areas are unavailable.`;
  }
};
