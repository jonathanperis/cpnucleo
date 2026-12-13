// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError, type SessionClaims } from '~/lib/api/http-client';
import { webApiClient } from '~/lib/api/webapi-client';
import { showBuiltPage } from '~/test/page-markup';
import { mountProjectView } from './project-view';

const member: SessionClaims = { sub: 'u-1', login: 'ana@cpnucleo.test', isAdmin: false };

beforeEach(() => showBuiltPage('projects/view'));
afterEach(() => { vi.restoreAllMocks(); document.body.replaceChildren(); });

describe('project overview', () => {
  it('explains when no id is provided or when a project is not found', async () => {
    const root = document.querySelector<HTMLElement>('[data-project-view]')!;
    await mountProjectView(root, null, new AbortController().signal, member);
    expect(root.querySelector('[data-view-error]')?.textContent).toContain('No project was selected');

    showBuiltPage('projects/view');
    const missingRoot = document.querySelector<HTMLElement>('[data-project-view]')!;
    vi.spyOn(webApiClient, 'get').mockRejectedValue(new ApiError(404, 'Not found'));
    await mountProjectView(missingRoot, 'p-404', new AbortController().signal, member);
    expect(missingRoot.querySelector('[data-view-error]')?.textContent).toContain('may have been deleted');
  });

  it('renders stats, tasks, non-admin member labels, and truncation notices', async () => {
    vi.spyOn(webApiClient, 'get').mockResolvedValue({ id: 'p-1', name: 'Atlas', organizationId: 'org-1' });
    vi.spyOn(webApiClient, 'lookup').mockResolvedValue([{ id: 'org-1', name: 'Core Org' }]);
    vi.spyOn(webApiClient, 'list').mockImplementation(async (key) => {
      if (key === 'assignments') {
        return {
          items: [{ id: 't-1', name: 'Design API', userId: 'u-2', workflowId: 's-1', endDate: '2020-01-01T00:00:00Z', amountHours: 5 }],
          totalCount: 600,
        };
      }
      if (key === 'userProjects') {
        return { items: [{ id: 'up-1', userId: 'u-1' }, { id: 'up-2', userId: 'u-2' }], totalCount: 2 };
      }
      return { items: [{ id: 's-1', name: 'Todo', order: 1 }, { id: 's-2', name: 'Done', order: 2 }], totalCount: 2 };
    });

    const root = document.querySelector<HTMLElement>('[data-project-view]')!;
    await mountProjectView(root, 'p-1', new AbortController().signal, member);

    expect(root.querySelector('[data-title]')?.textContent).toBe('Atlas');
    expect(root.querySelector('[data-organization]')?.textContent).toContain('Core Org');
    expect(root.querySelector('[data-stat="overdue"]')?.textContent).toBe('1');
    expect(root.querySelector('[data-stat="hours"]')?.textContent).toBe('5');
    expect(root.querySelector('[data-tasks]')?.textContent).toContain('Showing the first 1 of 600 tasks.');
    expect(root.querySelector('[data-members]')?.textContent).toContain('ana@cpnucleo.test (you)');
    expect(root.querySelector('[data-members]')?.textContent).toContain('Team member');
    expect(root.querySelector('[data-view-body]')?.getAttribute('aria-busy')).toBe('false');
  });
});
