// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { showToast } from './toast';

beforeEach(() => {
  document.body.innerHTML = '<div data-toasts></div>';
});

afterEach(() => {
  vi.useRealTimers();
  document.body.replaceChildren();
});

describe('toast notifications', () => {
  it('renders messages safely via textContent and supports actions, links, pause on hover, and auto-dismiss', async () => {
    vi.useFakeTimers();
    const run = vi.fn();
    showToast('<img src=x onerror=alert(1)> saved', {
      tone: 'danger',
      link: { label: 'Open', href: '/projects/view/?id=1' },
      action: { label: 'Undo', run },
      durationMs: 2000,
    });

    const region = document.querySelector('[data-toasts]')!;
    const toast = region.querySelector('[data-toast="danger"]')!;
    expect(toast.querySelector('img')).toBeNull();
    expect(toast.textContent).toContain('<img src=x onerror=alert(1)> saved');
    expect(toast.querySelector('a')?.getAttribute('href')).toBe('/projects/view/?id=1');

    toast.dispatchEvent(new Event('pointerenter'));
    await vi.advanceTimersByTimeAsync(2500);
    expect(region.children).toHaveLength(1);

    toast.dispatchEvent(new Event('pointerleave'));
    await vi.advanceTimersByTimeAsync(2000);
    expect(region.children).toHaveLength(0);

    showToast('Deleted', { action: { label: 'Undo', run } });
    document.querySelector<HTMLButtonElement>('[data-toast-action]')!.click();
    expect(run).toHaveBeenCalledTimes(1);
    expect(region.children).toHaveLength(0);
  });
});
