// @vitest-environment jsdom
import { afterEach, describe, expect, it, vi } from 'vitest';
import { webApiClient } from '~/lib/api/webapi-client';
import { fillList, isDoneStep, label, loadLabels, loadSteps, shortLabel } from './related';

afterEach(() => vi.restoreAllMocks());

describe('record helpers', () => {
  it('picks concise labels and identifies the final workflow step', () => {
    expect(shortLabel({ id: '1', name: '  Atlas  ', description: 'Long text' })).toBe('Atlas');
    expect(shortLabel({ id: '1', description: 'Standup' })).toBe('Standup');
    expect(isDoneStep([{ id: 'a' }, { id: 'b' }], 'b')).toBe(true);
    expect(isDoneStep([{ id: 'a' }], 'a')).toBe(false);
  });

  it('resolves non-admin user labels locally without querying /api/users', async () => {
    const lookup = vi.spyOn(webApiClient, 'lookup').mockResolvedValue([]);
    const labels = await loadLabels('users', ['me', 'other', ''], new AbortController().signal, {
      sub: 'me', login: 'ana@cpnucleo.local', isAdmin: false,
    });
    expect(lookup).not.toHaveBeenCalled();
    expect(label(labels, 'me')).toBe('ana@cpnucleo.local (you)');
    expect(label(labels, 'other')).toBe('Team member');
    expect(label(labels, 'unknown')).toBe('Unavailable');
  });

  it('orders workflow steps by order and renders empty list messages', async () => {
    vi.spyOn(webApiClient, 'listAll').mockResolvedValue([
      { id: 'done', order: 2 },
      { id: 'todo', order: 1 },
    ]);
    const steps = await loadSteps(new AbortController().signal);
    expect(steps.map(s => s.id)).toEqual(['todo', 'done']);

    const list = document.createElement('ul');
    fillList(list, [], 'Nothing yet.');
    expect(list.textContent).toBe('Nothing yet.');
  });
});
