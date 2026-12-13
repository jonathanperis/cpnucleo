import { filterFields, recordHref } from '~/lib/api/resource-metadata';
import type { FieldMetadata } from '~/lib/api/types';
import { createIcon } from '~/lib/icons';
import { visibleColumns } from './columns';
import { buildPaginationItems, getLastPage } from './pagination';
import { displayEntityLabel, displayFieldText, recordLabel } from './relation-display';
import {
  actionButton,
  linkedRelations,
  restoreFocusTarget,
  type CellContent,
  type CrudContext,
  type FocusReturn,
} from './crud-types';

const statusTone: Record<string, string> = {
  Live: 'text-success',
  Updated: 'text-accent',
  Connecting: 'text-warning',
  Reconnecting: 'text-warning',
};

const cellClass = (field: FieldMetadata, index: number) => {
  if (field.name === 'createdAt') return 'whitespace-nowrap tabular-nums text-subtle';
  if (field.type === 'number') return 'text-right tabular-nums text-muted';
  if (field.type === 'date' || field.type === 'datetime-local') return 'whitespace-nowrap tabular-nums text-muted';
  return index === 0 ? 'max-w-xs truncate font-medium text-ink' : 'max-w-56 truncate text-muted';
};

/** What a cell shows: resolved text, a link for records with their own page, or a placeholder. */
export const cellContent = (ctx: CrudContext, field: FieldMetadata, value: unknown): CellContent => {
  if (!field.relation || value === null || value === undefined || value === '') {
    return { text: displayFieldText(field, value, ctx.relations), state: 'ready' };
  }
  const id = String(value);
  const record = ctx.relations[field.relation]?.find(entity => String(entity.id ?? '') === id);
  if (record) {
    return {
      text: displayEntityLabel(record),
      href: linkedRelations.has(field.relation) ? recordHref(field.relation, id) : undefined,
      state: 'ready',
    };
  }
  return ctx.attempted[field.relation]?.has(id) ? { text: 'Unavailable', state: 'missing' } : { text: '', state: 'pending' };
};

const filtersActive = (ctx: CrudContext) =>
  Boolean(ctx.state.search) || Object.keys(ctx.state.filters).length > 0 || ctx.state.ids.length > 0;

const renderSortHeaders = (ctx: CrudContext) => {
  const shown = new Set(visibleColumns(ctx.resource, ctx.hiddenColumns).map(field => field.name));
  for (const button of ctx.root.querySelectorAll<HTMLButtonElement>('[data-sort]')) {
    const header = button.closest('th')!;
    const active = button.dataset.sort === ctx.state.sort;
    const sort = active ? (ctx.state.order === 'asc' ? 'ascending' : 'descending') : 'none';
    header.hidden = !shown.has(button.dataset.sort!);
    if (header.getAttribute('aria-sort') === sort && button.querySelector('svg')) continue;
    header.setAttribute('aria-sort', sort);
    button.querySelector<HTMLElement>('[data-sort-icon]')!.replaceChildren(
      createIcon(active ? (ctx.state.order === 'asc' ? 'sortAsc' : 'sortDesc') : 'sort', `size-3.5 ${active ? 'text-accent-text' : 'sort-idle'}`),
    );
  }
  ctx.query<HTMLElement>('[data-select-col]').hidden = !ctx.canWrite;
};

export const renderSelection = (ctx: CrudContext) => {
  const pageIds = ctx.items.map(item => String(item.id));
  const onPage = pageIds.filter(id => ctx.selectedIds.has(id)).length;
  ctx.selectAll.checked = pageIds.length > 0 && onPage === pageIds.length;
  ctx.selectAll.indeterminate = onPage > 0 && onPage < pageIds.length;
  ctx.query<HTMLElement>('[data-selection-bar]').hidden = ctx.selectedIds.size === 0;
  ctx.query<HTMLElement>('[data-selection-count]').textContent = ctx.selectedIds.size === 0 ? '' : `${ctx.countLabel(ctx.selectedIds.size)} selected`;
  for (const box of ctx.root.querySelectorAll<HTMLInputElement>('[data-select]')) {
    box.checked = ctx.selectedIds.has(box.dataset.select!);
  }
};

const renderChips = (ctx: CrudContext) => {
  const chips = ctx.query<HTMLElement>('[data-filter-chips]');
  const entries: { key: string; label: string }[] = [];
  for (const field of filterFields(ctx.resource)) {
    const value = ctx.state.filters[field.name];
    if (!value) continue;
    const content = cellContent(ctx, field, value);
    entries.push({ key: field.name, label: `${field.label}: ${content.state === 'ready' ? content.text : content.state === 'missing' ? 'Unavailable' : '…'}` });
  }
  if (ctx.state.ids.length > 0) entries.push({ key: 'ids', label: `${ctx.countLabel(ctx.state.ids.length)} linked` });
  const signature = JSON.stringify(entries);
  if (chips.dataset.signature === signature) return;
  chips.dataset.signature = signature;
  chips.replaceChildren(...entries.map(entry => {
    const item = document.createElement('li');
    item.className = 'chip';
    const text = document.createElement('span');
    text.className = 'truncate';
    text.textContent = entry.label;
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.dataset.action = 'remove-filter';
    remove.dataset.filter = entry.key;
    remove.className = 'chip-remove';
    remove.setAttribute('aria-label', `Remove filter ${entry.label}`);
    remove.append(createIcon('close', 'size-3'));
    item.append(createIcon('filter', 'size-3 flex-none text-subtle'), text, remove);
    return item;
  }));
};

const renderPagination = (ctx: CrudContext, lastPage: number) => {
  const nav = ctx.query<HTMLElement>('[data-pagination]');
  nav.dataset.currentPage = String(ctx.state.page);
  const pageSignature = `${ctx.state.page}:${lastPage}`;
  if (pageSignature === ctx.renderedPages) return;
  ctx.renderedPages = pageSignature;
  nav.replaceChildren();
  const addPage = (label: string, target: number, disabled = false) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.dataset.action = 'page';
    button.dataset.page = String(target);
    button.disabled = disabled;
    button.className = 'page-button';
    const step = label === 'Previous' || label === 'Next';
    if (step) button.append(createIcon(label === 'Previous' ? 'chevronLeft' : 'chevronRight'));
    else button.textContent = label;
    button.setAttribute('aria-label', step ? `${label} Page` : `Page ${label}`);
    button.setAttribute('aria-disabled', String(disabled));
    if (Number(label) === ctx.state.page) button.setAttribute('aria-current', 'page');
    nav.append(button);
  };
  addPage('Previous', ctx.state.page - 1, ctx.state.page === 1);
  for (const value of buildPaginationItems(ctx.state.page, lastPage)) {
    if (typeof value === 'number') addPage(String(value), value);
    else {
      const dots = document.createElement('span');
      dots.textContent = '…';
      dots.className = 'px-1 text-subtle';
      dots.setAttribute('aria-hidden', 'true');
      nav.append(dots);
    }
  }
  addPage('Next', ctx.state.page + 1, ctx.state.page === lastPage);
};

export const renderTable = (ctx: CrudContext) => {
  const lastPage = getLastPage(ctx.total, ctx.state.pageSize);
  const summary = `${ctx.total} ${ctx.total === 1 ? 'record' : 'records'} · page ${ctx.state.page} of ${lastPage} · ${ctx.status}`;
  if (summary !== ctx.renderedSummary) {
    ctx.renderedSummary = summary;
    ctx.query<HTMLElement>('[data-summary]').textContent = summary;
    ctx.query<HTMLElement>('[data-live-dot]').className = `status-dot ${statusTone[ctx.status] ?? 'text-subtle'}`;
  }
  renderSortHeaders(ctx);
  renderChips(ctx);
  const columns = visibleColumns(ctx.resource, ctx.hiddenColumns);
  const body = ctx.query<HTMLTableSectionElement>('[data-records]');
  const rowSignature = JSON.stringify([
    ctx.canWrite,
    [...ctx.highlightIds],
    columns.map(field => field.name),
    ctx.items.map(item => [item.id, ...columns.map(field => cellContent(ctx, field, item[field.name]))]),
  ]);
  if (rowSignature !== ctx.renderedRows) {
    ctx.renderedRows = rowSignature;
    const active = document.activeElement as HTMLElement | null;
    const focusedRowAction: FocusReturn | null = active && body.contains(active) && active.dataset.action
      ? { action: active.dataset.action, id: active.dataset.id }
      : null;
    body.replaceChildren(...ctx.items.map(item => {
      const row = document.createElement('tr');
      const id = String(item.id);
      const label = recordLabel(ctx.resource, item, ctx.relations);
      if (ctx.highlightIds.has(id)) row.className = 'row-highlight';
      if (ctx.canWrite) {
        const cell = row.insertCell();
        cell.className = 'col-select';
        const box = document.createElement('input');
        box.type = 'checkbox';
        box.className = 'checkbox';
        box.dataset.select = id;
        box.checked = ctx.selectedIds.has(id);
        box.setAttribute('aria-label', `Select ${label}`);
        cell.append(box);
      }
      columns.forEach((field, index) => {
        const cell = row.insertCell();
        const content = cellContent(ctx, field, item[field.name]);
        cell.className = cellClass(field, index);
        cell.dataset.label = field.label;
        if (content.state === 'pending') {
          const placeholder = document.createElement('span');
          placeholder.className = 'skeleton inline-block h-3.5 w-24 align-middle';
          placeholder.setAttribute('aria-hidden', 'true');
          const loading = document.createElement('span');
          loading.className = 'sr-only';
          loading.textContent = 'Loading';
          cell.append(placeholder, loading);
        } else if (content.href) {
          const link = document.createElement('a');
          link.href = content.href;
          link.className = 'table-link';
          link.textContent = content.text;
          cell.append(link);
        } else {
          cell.textContent = content.text;
          if (content.state === 'missing') {
            cell.title = `Deleted or not visible to you (${String(item[field.name])})`;
            cell.classList.add('italic');
          }
        }
        if (content.text.length > 32) cell.title = content.text;
      });
      const actions = row.insertCell();
      actions.className = 'col-actions whitespace-nowrap py-1.5 text-right';
      const group = document.createElement('div');
      group.className = 'inline-flex items-center gap-0.5';
      group.append(actionButton('eye', 'Details', 'details', id, `Details for ${label}`));
      if (ctx.canWrite) {
        group.append(
          actionButton('pencil', 'Edit', 'edit', id, `Edit ${label}`),
          actionButton('trash', 'Delete', 'delete', id, `Delete ${label}`, 'btn-danger'),
        );
      }
      actions.append(group);
      return row;
    }));
    // Live snapshots replace the rows; keep keyboard focus on the equivalent row button, or on a
    // stable control when that row is gone (for example after deleting it).
    if (focusedRowAction) {
      ctx.focusReturn = focusedRowAction;
      ctx.restoreFocusAfterRowsChange = false;
      restoreFocusTarget(ctx);
    } else if (ctx.restoreFocusAfterRowsChange) {
      ctx.restoreFocusAfterRowsChange = false;
      if (document.activeElement === document.body || document.activeElement === null) restoreFocusTarget(ctx);
    }
  }
  renderSelection(ctx);
  const filtered = filtersActive(ctx);
  ctx.query<HTMLElement>('[data-empty-state]').hidden = ctx.items.length > 0;
  ctx.query<HTMLElement>('[data-empty]').textContent = !ctx.loaded
    ? 'Loading records…'
    : filtered ? `No ${ctx.plural} match the current search and filters.` : `No ${ctx.plural} yet.${ctx.canWrite ? ` Use “New ${ctx.singular}” to add the first one.` : ''}`;
  ctx.query<HTMLElement>('[data-action="reset-view"]').hidden = !filtered;
  ctx.query<HTMLTableElement>('[data-table]').hidden = ctx.items.length === 0;
  renderPagination(ctx, lastPage);
};
