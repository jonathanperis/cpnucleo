// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { beginRequest, clearRequestLog } from '~/lib/api/request-log';
import { showBuiltPage } from '~/test/page-markup';
import { describeEntry, inspectorStorageKey, mountRequestInspector } from './request-inspector';

let stop = () => {};

beforeEach(() => {
  sessionStorage.clear();
  clearRequestLog();
  vi.spyOn(globalThis, 'requestAnimationFrame').mockImplementation(cb => { cb(0); return 1; });
  showBuiltPage('projects');
});

afterEach(() => {
  stop();
  vi.restoreAllMocks();
  document.body.replaceChildren();
});

describe('request inspector', () => {
  it('formats status tones and stream snapshots', () => {
    expect(describeEntry({ id: 1, method: 'GET', url: '/x', kind: 'json', startedAt: 0, status: null, durationMs: null, events: 0, open: false })).toEqual({ label: 'Pending', tone: 'text-subtle' });
    expect(describeEntry({ id: 2, method: 'GET', url: '/x', kind: 'stream', startedAt: 0, status: 200, durationMs: 10, events: 3, open: true })).toEqual({ label: '200 · live · 3 snapshots', tone: 'text-success' });
    expect(describeEntry({ id: 3, method: 'POST', url: '/x', kind: 'json', startedAt: 0, status: 500, durationMs: 5, events: 0, open: false })).toEqual({ label: '500', tone: 'text-danger' });
  });

  it('toggles visibility, renders entries safely, persists state, and returns focus on Escape', () => {
    const panel = document.querySelector<HTMLElement>('[data-inspector]')!;
    const toggles = [...document.querySelectorAll<HTMLButtonElement>('[data-toggle-inspector]')];
    stop = mountRequestInspector(panel, toggles);

    expect(panel.hidden).toBe(true);
    toggles[0].click();
    expect(panel.hidden).toBe(false);
    expect(toggles[0].getAttribute('aria-expanded')).toBe('true');
    expect(sessionStorage.getItem(inspectorStorageKey)).toBe('1');

    const log = beginRequest('GET', 'http://localhost:5100/api/projects?search=<img src=x>', 'json');
    log.respond(200);
    log.finish();

    const list = panel.querySelector('[data-inspector-list]')!;
    expect(list.querySelector('img')).toBeNull();
    expect(list.textContent).toContain('/api/projects?search=%3Cimg%20src=x%3E');

    panel.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    expect(panel.hidden).toBe(true);
    expect(document.activeElement).toBe(toggles[0]);
  });
});
