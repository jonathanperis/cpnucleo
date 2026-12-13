// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { SessionClaims } from '~/lib/api/http-client';
import { webApiClient } from '~/lib/api/webapi-client';
import { polyfillDialogs, showBuiltPage } from '~/test/page-markup';
import { mountCommandPalette, searchableResources, SEARCH_DEBOUNCE_MS } from './command-palette';

const member: SessionClaims = { sub: 'user-7', login: 'learner', isAdmin: false };
let stop = () => {};
beforeEach(() => { polyfillDialogs(); showBuiltPage('projects'); });
afterEach(() => { stop(); vi.restoreAllMocks(); vi.useRealTimers(); document.body.replaceChildren(); });

describe('command palette', () => {
  it('searches only areas with their own text that the person can read', () => {
    const keys = searchableResources(member).map(resource => resource.key);
    expect(keys).not.toContain('users');
    expect(keys).not.toContain('userProjects');
    expect(keys).toContain('assignments');
    expect(searchableResources({ ...member, isAdmin: true }).map(resource => resource.key)).toContain('users');
  });

  it('opens with Ctrl+K, lists pages, then searches records and opens the highlighted result with Enter', async () => {
    vi.useFakeTimers();
    vi.spyOn(webApiClient, 'list').mockImplementation(async key => ({ items: key === 'projects' ? [{ id: 'p-1', name: 'Atlas' }] : [], totalCount: 1 }));
    const dialog = document.querySelector<HTMLDialogElement>('[data-palette]')!;
    stop = mountCommandPalette(dialog, member);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'k', ctrlKey: true, bubbles: true }));
    expect(dialog.open).toBe(true);
    const input = dialog.querySelector<HTMLInputElement>('[data-palette-input]')!;
    expect(dialog.textContent).toContain('Board');
    input.value = 'atl';
    input.dispatchEvent(new Event('input'));
    await vi.advanceTimersByTimeAsync(SEARCH_DEBOUNCE_MS);
    await vi.waitFor(() => expect(dialog.querySelector('[data-palette-status]')?.textContent).toBe('1 record found.'));
    expect(webApiClient.list).toHaveBeenCalledWith('projects', 1, 5, expect.any(AbortSignal), 'atl');
    const result = dialog.querySelector<HTMLAnchorElement>('a[href="/projects/view/?id=p-1"]')!;
    expect(result.textContent).toContain('Atlas');
    expect(result.getAttribute('aria-selected')).toBe('true');
    expect(input.getAttribute('aria-activedescendant')).toBe(result.id);
    const click = vi.spyOn(result, 'click').mockImplementation(() => undefined);
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }));
    expect(click).toHaveBeenCalled();
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }));
    expect(dialog.open).toBe(false);
    expect(input.getAttribute('aria-expanded')).toBe('false');
  });

  it('streams faster resource results progressively, uses role=group, restores focus, and surfaces failures', async () => {
    vi.useFakeTimers();
    const trigger = document.querySelector<HTMLButtonElement>('[data-open-palette]')!;
    trigger.focus();

    let resolveTasks!: (value: { items: { id: string; name: string }[]; totalCount: number }) => void;
    vi.spyOn(webApiClient, 'list').mockImplementation(key => {
      if (key === 'projects') return Promise.resolve({ items: [{ id: 'p-1', name: 'Atlas' }], totalCount: 1 });
      if (key === 'assignments') return new Promise(resolve => { resolveTasks = resolve; });
      return Promise.reject(new Error('Network down'));
    });

    const dialog = document.querySelector<HTMLDialogElement>('[data-palette]')!;
    stop = mountCommandPalette(dialog, member);
    trigger.click();
    expect(dialog.open).toBe(true);
    const input = dialog.querySelector<HTMLInputElement>('[data-palette-input]')!;
    input.value = 'at';
    input.dispatchEvent(new Event('input'));
    await vi.advanceTimersByTimeAsync(SEARCH_DEBOUNCE_MS);

    // Projects appears immediately before assignments resolves!
    await vi.waitFor(() => expect(dialog.querySelector('a[href="/projects/view/?id=p-1"]')).not.toBeNull());
    expect(dialog.querySelectorAll('[role="group"]').length).toBeGreaterThanOrEqual(1);
    expect(input.getAttribute('aria-expanded')).toBe('true');

    resolveTasks({ items: [{ id: 't-1', name: 'Build Atlas' }], totalCount: 1 });
    await vi.waitFor(() => expect(dialog.querySelector('[data-palette-status]')?.textContent).toContain('2 records found.'));
    expect(dialog.querySelector('[data-palette-status]')?.textContent).toContain('unavailable');

    dialog.close();
    expect(document.activeElement).toBe(trigger);
  });
});
