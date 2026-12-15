// @vitest-environment jsdom
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { accountClient } from '~/lib/api/account-client';
import { webApiClient } from '~/lib/api/webapi-client';
import { loadMyWork, summarizeTasks } from './my-work';

beforeEach(() => {
  document.body.innerHTML = new DOMParser().parseFromString(readFileSync(resolve('dist/index.html'), 'utf8'), 'text/html').body.innerHTML;
});
afterEach(() => vi.restoreAllMocks());

describe('my work summary', () => {
  it('lists open tasks by due day and counts overdue and due-this-week tasks', () => {
    const steps = [{ id: 'todo', order: 1 }, { id: 'done', order: 2 }];
    const now = new Date('2026-10-07T12:00:00Z');
    const { open, overdue, dueSoon } = summarizeTasks([
      { id: 'late', endDate: '2026-10-01T00:00:00Z', workflowId: 'todo' },
      { id: 'finished', endDate: '2026-09-01T00:00:00Z', workflowId: 'done' },
      { id: 'later', endDate: '2026-11-01T00:00:00Z', workflowId: 'todo' },
      { id: 'soon', endDate: '2026-10-09T00:00:00Z', workflowId: 'todo' },
    ], steps, now);
    expect(open.map(task => task.id)).toEqual(['late', 'soon', 'later']);
    expect(overdue).toBe(1);
    expect(dueSoon).toBe(1);
  });

  it('batches project label lookups into one call and returns the workflow count for Home counters', async () => {
    vi.spyOn(accountClient, 'getProfile').mockResolvedValue({ id: 'u-1', name: 'Ana', login: 'ana' });
    vi.spyOn(webApiClient, 'listAll').mockImplementation(async key => {
      if (key === 'assignments') return [{ id: 't-1', name: 'Task 1', projectId: 'p-1', workflowId: 's-1', endDate: '2099-01-01T00:00:00Z' }];
      if (key === 'workflows') return [{ id: 's-1', name: 'Todo', order: 1 }, { id: 's-2', name: 'Done', order: 2 }];
      if (key === 'userProjects') return [{ id: 'up-1', projectId: 'p-2', userId: 'u-1' }];
      return [{ id: 'a-1', amountHours: 4, keepDate: '2026-10-07T10:00:00Z' }];
    });
    const lookup = vi.spyOn(webApiClient, 'lookup').mockResolvedValue([
      { id: 'p-1', name: 'Atlas' },
      { id: 'p-2', name: 'Borealis' },
    ]);

    const result = await loadMyWork(document.querySelector<HTMLElement>('[data-home]')!, new AbortController().signal, {
      sub: 'u-1', login: 'ana', isAdmin: false,
    });

    expect(result.workflowsCount).toBe(2);
    expect(lookup).toHaveBeenCalledTimes(1);
    expect(lookup).toHaveBeenCalledWith('projects', ['p-1', 'p-2'], expect.any(AbortSignal));
    expect(document.querySelector('[data-my-tasks]')?.textContent).toContain('Atlas');
    expect(document.querySelector('[data-my-projects]')?.textContent).toContain('Borealis');
  });

  it('delivers workflowsCount through onWorkflowsCount before the rest of My work settles', async () => {
    vi.spyOn(accountClient, 'getProfile').mockResolvedValue({ id: 'u-1', name: 'Ana', login: 'ana' });
    let resolveTasks!: (items: Record<string, unknown>[]) => void;
    vi.spyOn(webApiClient, 'listAll').mockImplementation(async key => {
      if (key === 'workflows') return [{ id: 's-1', name: 'Todo', order: 1 }, { id: 's-2', name: 'Done', order: 2 }];
      if (key === 'assignments') return new Promise(resolve => { resolveTasks = resolve; });
      return [];
    });
    vi.spyOn(webApiClient, 'lookup').mockResolvedValue([]);

    const onWorkflowsCount = vi.fn();
    const pending = loadMyWork(
      document.querySelector<HTMLElement>('[data-home]')!,
      new AbortController().signal,
      { sub: 'u-1', login: 'ana', isAdmin: false },
      { onWorkflowsCount },
    );

    await vi.waitFor(() => expect(onWorkflowsCount).toHaveBeenCalledExactlyOnceWith(2));
    resolveTasks([]);
    await expect(pending).resolves.toEqual({ workflowsCount: 2 });
  });
});
