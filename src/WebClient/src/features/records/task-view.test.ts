// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, type SessionClaims } from '~/lib/api/http-client';
import { webApiClient } from '~/lib/api/webapi-client';
import { showBuiltPage } from '~/test/page-markup';
import { mountTaskView } from './task-view';

const member: SessionClaims = { sub: 'u-1', login: 'ana@cpnucleo.test', isAdmin: false };

beforeEach(() => showBuiltPage('assignments/view'));
afterEach(() => { vi.restoreAllMocks(); document.body.replaceChildren(); });

describe('task overview', () => {
  it('handles missing ids and 404 responses cleanly', async () => {
    const root = document.querySelector<HTMLElement>('[data-task-view]')!;
    await mountTaskView(root, null, new AbortController().signal, member);
    expect(root.querySelector('[data-view-error]')?.textContent).toContain('No task was selected');

    showBuiltPage('assignments/view');
    const missingRoot = document.querySelector<HTMLElement>('[data-task-view]')!;
    vi.spyOn(webApiClient, 'get').mockRejectedValue(new ApiError(404, 'Not found'));
    await mountTaskView(missingRoot, 't-404', new AbortController().signal, member);
    expect(missingRoot.querySelector('[data-view-error]')?.textContent).toContain('may have been deleted');
  });

  it('clamps meter aria-valuenow at 100 while preserving full aria-valuetext and shows truncation notes', async () => {
    vi.spyOn(webApiClient, 'get').mockResolvedValue({
      id: 't-1',
      name: 'Build API',
      description: 'Endpoints',
      projectId: 'p-1',
      workflowId: 's-1',
      userId: 'u-1',
      assignmentTypeId: 'at-1',
      startDate: '2026-10-01T00:00:00Z',
      endDate: '2026-10-10T00:00:00Z',
      amountHours: 4,
    });
    vi.spyOn(webApiClient, 'lookup').mockImplementation(async key => {
      if (key === 'projects') return [{ id: 'p-1', name: 'Atlas' }];
      if (key === 'assignmentTypes') return [{ id: 'at-1', name: 'Feature' }];
      return [{ id: 'imp-1', name: 'Waiting review' }];
    });
    vi.spyOn(webApiClient, 'list').mockImplementation(async key => {
      if (key === 'appointments') {
        return {
          items: [{ id: 'e-1', keepDate: '2026-10-05T10:00:00Z', description: 'Deep work', userId: 'u-1', amountHours: 6 }],
          totalCount: 550,
        };
      }
      if (key === 'assignmentImpediments') {
        return { items: [{ id: 'ai-1', impedimentId: 'imp-1', description: 'Blocked' }], totalCount: 1 };
      }
      if (key === 'userAssignments') {
        return { items: [{ id: 'ua-1', userId: 'u-2' }], totalCount: 1 };
      }
      return { items: [{ id: 's-1', name: 'In progress', order: 1 }, { id: 's-2', name: 'Done', order: 2 }], totalCount: 2 };
    });

    const root = document.querySelector<HTMLElement>('[data-task-view]')!;
    await mountTaskView(root, 't-1', new AbortController().signal, member);

    const meterBar = root.querySelector<HTMLElement>('[data-hours-bar]')!;
    expect(meterBar.getAttribute('aria-valuenow')).toBe('100');
    expect(meterBar.getAttribute('aria-valuetext')).toBe('6 of 4 hours (150%)');
    expect(root.querySelector('[data-hours-note]')?.textContent).toBe('2 hours over the estimate.');
    expect(root.querySelector('[data-entries]')?.textContent).toContain('Showing the first 1 of 550 entries.');
    expect(root.querySelector('[data-people]')?.textContent).toContain('Team member');
    expect(root.querySelector('[data-view-body]')?.getAttribute('aria-busy')).toBe('false');
  });

  it('launches task and child list requests in parallel without waiting for the task lookup first', async () => {
    let resolveTask!: (task: Record<string, unknown>) => void;
    vi.spyOn(webApiClient, 'get').mockImplementation(() => new Promise(resolve => { resolveTask = resolve; }));
    const listStarted: string[] = [];
    vi.spyOn(webApiClient, 'list').mockImplementation(async key => {
      listStarted.push(key);
      if (key === 'workflows') return { items: [{ id: 's-1', name: 'In progress', order: 1 }], totalCount: 1 };
      return { items: [], totalCount: 0 };
    });
    vi.spyOn(webApiClient, 'lookup').mockImplementation(async key => (
      key === 'projects' ? [{ id: 'p-1', name: 'Atlas' }] : [{ id: 'at-1', name: 'Feature' }]
    ));

    const root = document.querySelector<HTMLElement>('[data-task-view]')!;
    const done = mountTaskView(root, 't-1', new AbortController().signal, member);

    await vi.waitFor(() => expect(listStarted).toEqual(expect.arrayContaining(['assignmentImpediments', 'userAssignments', 'appointments', 'workflows'])));
    resolveTask({
      id: 't-1', name: 'Build API', description: 'Endpoints', projectId: 'p-1', workflowId: 's-1',
      userId: 'u-1', assignmentTypeId: 'at-1', startDate: '2026-10-01T00:00:00Z', endDate: '2026-10-10T00:00:00Z', amountHours: 4,
    });
    await done;

    expect(root.querySelector('[data-title]')?.textContent).toBe('Build API');
    expect(root.querySelector('[data-facts]')?.textContent).toContain('Atlas');
    expect(root.querySelector('[data-view-body]')?.getAttribute('aria-busy')).toBe('false');
  });
});
