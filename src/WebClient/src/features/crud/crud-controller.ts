import { findResource, formFields } from '~/lib/api/resource-metadata';
import { toSortColumn, webApiClient } from '~/lib/api/webapi-client';
import { getSessionClaims, type SessionClaims } from '~/lib/api/http-client';
import type { ApiEntity, ResourceKey } from '~/lib/api/types';
import { showToast } from '~/lib/ui/toast';
import { readHiddenColumns, writeHiddenColumns } from './columns';
import { confirmAction, installModalHandlers, openForm, requestCloseForm, showDetails } from './crud-modals';
import { abortRelationSearches, configureRelationPickers, loadMissingLabels, loadOptions, seedRestrictedUsers } from './crud-relations';
import { renderSelection, renderTable } from './crud-table';
import { HIGHLIGHT_MS, messageOf, restoreFocusTarget, SEARCH_DEBOUNCE_MS, type CrudContext } from './crud-types';
import { defaultOrderFor, parseListState, serializeListState } from './list-state';
import { getLastPage } from './pagination';
import { recordLabel } from './relation-display';
import { watchListing } from './watch-list';

export { SEARCH_DEBOUNCE_MS };

interface MountOptions {
  /** Where list state is read from and written to; the page location by default. */
  location?: Pick<Location, 'pathname' | 'search' | 'hash'>;
  history?: Pick<History, 'replaceState' | 'state'>;
}

export const mountCrudPage = (
  root: HTMLElement,
  session: SessionClaims | null = getSessionClaims(),
  { location = window.location, history = window.history }: MountOptions = {},
): (() => void) => {
  const resource = findResource(root.dataset.crud as ResourceKey);
  const query = <T extends Element>(selector: string) => root.querySelector<T>(selector)!;
  const form = query<HTMLFormElement>('[data-form]');
  const { state, intent } = parseListState(resource, location.search);

  // Authorization gating. The APIs enforce these rules; the UI only avoids offering actions that
  // would be rejected and explains why.
  const isAdmin = session?.isAdmin === true;
  const canRead = !resource.access.adminRead || isAdmin;
  const canWrite = !resource.access.adminWrite || isAdmin;
  // Non-admins cannot list /api/users, so person pickers offer only the signed-in user.
  const restrictUserPicker = !isAdmin;
  const currentUser: ApiEntity | null = session ? { id: session.sub, name: session.login, login: session.login } : null;

  let listing = new AbortController();
  let searchTimer: ReturnType<typeof setTimeout> | undefined;
  let intentHandled = false;

  const ctx: CrudContext = {
    root,
    resource,
    session,
    fields: formFields(resource),
    plural: resource.pluralLabel.toLowerCase(),
    singular: resource.label.toLowerCase(),
    isAdmin,
    canRead,
    canWrite,
    restrictUserPicker,
    currentUser,
    form,
    formDialog: query<HTMLDialogElement>('[data-form-dialog]'),
    alert: query<HTMLElement>('[data-error]'),
    formAlert: query<HTMLElement>('[data-form-error]'),
    dialog: query<HTMLDialogElement>('[data-details]'),
    confirmDialog: query<HTMLDialogElement>('[data-confirm]'),
    createButton: query<HTMLButtonElement>('[data-action="create"]'),
    heading: query<HTMLElement>('[data-heading]'),
    permissionNote: query<HTMLElement>('[data-permission-note]'),
    searchInput: query<HTMLInputElement>('[data-list-search]'),
    selectAll: query<HTMLInputElement>('[data-select-all]'),
    lifetime: new AbortController(),
    relations: restrictUserPicker && currentUser ? { users: [currentUser] } : {},
    attempted: {},
    options: {},
    relationSearches: {},
    relationTimers: new Map(),
    state,
    hiddenColumns: readHiddenColumns(resource),
    selectedIds: new Set(),
    highlightIds: new Set(),
    items: [],
    selected: null,
    total: 0,
    status: 'Connecting',
    renderedRows: '',
    renderedPages: '',
    renderedSummary: '',
    focusReturn: null,
    restoreFocusAfterRowsChange: false,
    initialFormValues: '',
    loaded: false,
    query,
    fieldControl: name => form.elements.namedItem(name) as HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement,
    fieldError: name => root.querySelector<HTMLElement>(`[data-field-error="${name}"]`),
    countLabel: count => `${count} ${count === 1 ? ctx.singular : ctx.plural}`,
    syncUrl: () => {
      history.replaceState(history.state, '', `${location.pathname}${serializeListState(ctx.state)}${location.hash}`);
    },
    fail: error => {
      ctx.alert.textContent = messageOf(error);
      ctx.alert.hidden = false;
    },
    highlight: id => {
      ctx.highlightIds.add(id);
      setTimeout(() => {
        ctx.highlightIds.delete(id);
        if (!ctx.lifetime.signal.aborted) ctx.render();
      }, HIGHLIGHT_MS);
    },
    render: () => renderTable(ctx),
    refresh: () => refresh(),
  };

  const handleIntent = async () => {
    if (intentHandled) return;
    intentHandled = true;
    if (intent.create && canWrite) {
      if (!ctx.formDialog.open) openForm(ctx, null);
    } else if (intent.editId && canWrite) {
      const item = ctx.items.find(candidate => candidate.id === intent.editId)
        ?? await webApiClient.get<ApiEntity>(resource.key, intent.editId, ctx.lifetime.signal).catch(() => null);
      if (ctx.lifetime.signal.aborted || ctx.formDialog.open) return;
      if (item?.id) {
        seedRestrictedUsers(ctx, [item]);
        openForm(ctx, item);
        void loadMissingLabels(ctx, listing.signal);
      } else {
        ctx.fail(new Error(`That ${ctx.singular} was not found. It may have been deleted, or you may not have access to it.`));
      }
    }
    if (intent.create || intent.editId) ctx.syncUrl();
  };

  const refresh = () => {
    listing.abort();
    listing = new AbortController();
    const signal = listing.signal;
    const requestedPage = ctx.state.page;
    const requestedSize = ctx.state.pageSize;
    ctx.alert.hidden = true;
    void watchListing(onLiveSnapshot => webApiClient.subscribeList(resource.key, requestedPage, requestedSize, (result, info) => {
      if (signal.aborted) return;
      if (info.live) onLiveSnapshot();
      ctx.total = result.totalCount ?? 0;
      const lastPage = getLastPage(ctx.total, ctx.state.pageSize);
      if (ctx.state.page > lastPage) {
        ctx.state.page = lastPage;
        ctx.syncUrl();
        refresh();
        return;
      }
      ctx.items = result.items ?? [];
      ctx.status = info.live ? 'Live' : 'Updated';
      ctx.loaded = true;
      const present = new Set(ctx.items.map(item => String(item.id)));
      for (const id of ctx.selectedIds) if (!present.has(id)) ctx.selectedIds.delete(id);
      seedRestrictedUsers(ctx, [...ctx.items, { ...ctx.state.filters }]);
      ctx.render();
      void loadMissingLabels(ctx, signal);
      void handleIntent();
    }, signal, {
      search: ctx.state.search,
      ids: ctx.state.ids,
      sort: { column: toSortColumn(ctx.state.sort), order: ctx.state.order === 'asc' ? 'ASC' : 'DESC' },
      filters: ctx.state.filters,
    }), signal, value => { ctx.status = value; ctx.render(); }).catch(error => { if (!signal.aborted) ctx.fail(error); });
  };

  /** Applies a change to what the list shows: back to page 1, selection cleared, URL updated. */
  const changeView = (change: () => void) => {
    change();
    ctx.state.page = 1;
    ctx.selectedIds.clear();
    ctx.syncUrl();
    ctx.renderedPages = '';
    refresh();
  };

  const restore = async (ids: string[], label: string) => {
    try {
      await webApiClient.restore(resource.key, ids);
      if (ctx.lifetime.signal.aborted) return;
      ids.forEach(ctx.highlight);
      showToast(`${label} restored.`);
      refresh();
    } catch (error) {
      if (!ctx.lifetime.signal.aborted) showToast(`Could not restore: ${messageOf(error)}`, { tone: 'danger' });
    }
  };

  const removeRecords = async (ids: string[], label: string) => {
    ctx.alert.hidden = true;
    await webApiClient.delete(resource.key, ids);
    if (ctx.lifetime.signal.aborted) return;
    ids.forEach(id => ctx.selectedIds.delete(id));
    showToast(`${label} deleted.`, { action: { label: 'Undo', run: () => restore(ids, label) } });
    refresh();
  };

  root.addEventListener('click', async event => {
    const target = (event.target as Element).closest<HTMLButtonElement>('button[data-action]');
    if (!target || target.disabled) return;
    const item = ctx.items.find(candidate => candidate.id === target.dataset.id);
    switch (target.dataset.action) {
      case 'create': if (canWrite) openForm(ctx, null, target); break;
      case 'edit': if (item && canWrite) openForm(ctx, item, target); break;
      case 'edit-from-details':
        if (item && canWrite) {
          ctx.dialog.close();
          openForm(ctx, item);
          ctx.focusReturn = { action: 'edit', id: target.dataset.id };
        }
        break;
      case 'cancel': await requestCloseForm(ctx); break;
      case 'refresh': refresh(); break;
      case 'page':
        ctx.state.page = Number(target.dataset.page);
        ctx.selectedIds.clear();
        ctx.syncUrl();
        refresh();
        break;
      case 'more': {
        const container = target.closest<HTMLElement>('[data-relation]')!;
        await loadOptions(ctx, container, 'more');
        break;
      }
      case 'remove-filter': {
        const key = target.dataset.filter!;
        changeView(() => {
          if (key === 'ids') ctx.state.ids = [];
          else delete ctx.state.filters[key as keyof typeof ctx.state.filters];
        });
        ctx.searchInput.focus();
        break;
      }
      case 'reset-view':
        changeView(() => {
          ctx.state.search = '';
          ctx.state.filters = {};
          ctx.state.ids = [];
          ctx.searchInput.value = '';
        });
        ctx.searchInput.focus();
        break;
      case 'clear-selection':
        ctx.selectedIds.clear();
        renderSelection(ctx);
        ctx.selectAll.focus();
        break;
      case 'delete-selected': {
        const ids = [...ctx.selectedIds];
        if (ids.length === 0 || !canWrite) break;
        const confirmed = await confirmAction(ctx, `${ctx.countLabel(ids.length)} will be removed together. They stay in the database as soft-deleted records, and you can undo right after.`, { title: `Delete ${ctx.countLabel(ids.length)}?` });
        if (!confirmed) { target.focus(); break; }
        target.disabled = true;
        try {
          await removeRecords(ids, ctx.countLabel(ids.length));
          ctx.restoreFocusAfterRowsChange = true;
          ctx.focusReturn = null;
        } catch (error) {
          if (!ctx.lifetime.signal.aborted) ctx.fail(error);
        } finally {
          target.disabled = false;
        }
        break;
      }
      case 'details': if (item) showDetails(ctx, item); break;
      case 'close-details': ctx.dialog.close(); break;
      case 'delete': {
        if (!item?.id || !canWrite) break;
        const label = recordLabel(resource, item, ctx.relations);
        const confirmed = await confirmAction(ctx, `“${label}” will be removed from ${ctx.plural}. It stays in the database as a soft-deleted record, and you can undo right after.`);
        // Not every browser returns focus to the trigger when a modal dialog closes, and a live
        // snapshot may have replaced the row meanwhile: focus its current Delete button, or the
        // stable fallback when the row is gone.
        ctx.focusReturn = { action: 'delete', id: target.dataset.id };
        restoreFocusTarget(ctx);
        if (!confirmed) break;
        target.disabled = true;
        try {
          await removeRecords([item.id], `“${label}”`);
          // The row disappears on the next snapshot; move focus to a stable control.
          ctx.focusReturn = null;
          ctx.restoreFocusAfterRowsChange = true;
        } catch (error) {
          if (!ctx.lifetime.signal.aborted) ctx.fail(error);
        } finally {
          target.disabled = false;
        }
      }
    }
  }, { signal: ctx.lifetime.signal });

  root.addEventListener('change', event => {
    const target = event.target as HTMLInputElement;
    if (target.matches('[data-select]')) {
      if (target.checked) ctx.selectedIds.add(target.dataset.select!);
      else ctx.selectedIds.delete(target.dataset.select!);
      renderSelection(ctx);
    } else if (target === ctx.selectAll) {
      for (const item of ctx.items) {
        if (ctx.selectAll.checked) ctx.selectedIds.add(String(item.id));
        else ctx.selectedIds.delete(String(item.id));
      }
      renderSelection(ctx);
    } else if (target.matches('[data-column-toggle]')) {
      const name = target.dataset.columnToggle!;
      if (target.checked) ctx.hiddenColumns.delete(name);
      else ctx.hiddenColumns.add(name);
      writeHiddenColumns(resource, ctx.hiddenColumns);
      ctx.render();
    }
  }, { signal: ctx.lifetime.signal });

  for (const button of root.querySelectorAll<HTMLButtonElement>('[data-sort]')) {
    button.addEventListener('click', () => {
      const field = button.dataset.sort!;
      changeView(() => {
        ctx.state.order = ctx.state.sort === field ? (ctx.state.order === 'asc' ? 'desc' : 'asc') : defaultOrderFor(field);
        ctx.state.sort = field;
      });
    }, { signal: ctx.lifetime.signal });
  }

  ctx.searchInput.value = ctx.state.search;
  ctx.searchInput.addEventListener('input', () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => {
      const value = ctx.searchInput.value.trim();
      if (value !== ctx.state.search) changeView(() => { ctx.state.search = value; });
    }, SEARCH_DEBOUNCE_MS);
  }, { signal: ctx.lifetime.signal });

  // "/" jumps to the list search, unless the person is typing or a dialog is open.
  document.addEventListener('keydown', event => {
    if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) return;
    const active = document.activeElement as HTMLElement | null;
    if (active?.closest('input, textarea, select, [contenteditable="true"]') || document.querySelector('dialog[open]')) return;
    event.preventDefault();
    ctx.searchInput.focus();
  }, { signal: ctx.lifetime.signal });

  for (const box of root.querySelectorAll<HTMLInputElement>('[data-column-toggle]')) {
    box.checked = !ctx.hiddenColumns.has(box.dataset.columnToggle!) || box.disabled;
  }

  const pageSize = query<HTMLSelectElement>('[data-page-size]');
  pageSize.value = String(ctx.state.pageSize);
  pageSize.addEventListener('change', event => {
    changeView(() => { ctx.state.pageSize = Number((event.target as HTMLSelectElement).value); });
  }, { signal: ctx.lifetime.signal });

  installModalHandlers(ctx);
  configureRelationPickers(ctx);

  if (!canWrite) {
    ctx.createButton.hidden = true;
    ctx.permissionNote.textContent = `Only administrators can create, edit or delete ${ctx.plural}. You can still browse them.`;
    ctx.permissionNote.hidden = false;
  }
  if (!canRead) {
    ctx.permissionNote.textContent = `${resource.pluralLabel} are managed by administrators. Your account does not have administrator access, so this list is not available.`;
    ctx.permissionNote.hidden = false;
    query<HTMLElement>('[data-listing]').hidden = true;
    return () => { ctx.lifetime.abort(); listing.abort(); };
  }

  ctx.render();
  refresh();
  return () => {
    ctx.lifetime.abort();
    listing.abort();
    abortRelationSearches(ctx);
    clearTimeout(searchTimer);
  };
};
