import type { ApiEntity, ResourceKey } from '~/lib/api/types';
import { findResource } from '~/lib/api/resource-metadata';
import { toSortColumn, webApiClient } from '~/lib/api/webapi-client';
import { withSelectedRelationOption } from './crud-field-values';
import { collectMissingRelationIds, displayEntityLabel, mergeRelationRecords } from './relation-display';
import { messageOf, RELATION_PAGE_SIZE, SEARCH_DEBOUNCE_MS, type CrudContext, type RelationSearch } from './crud-types';

export const relationKeys = (ctx: CrudContext) =>
  [...new Set(ctx.fields.map(field => field.relation).filter((key): key is ResourceKey => Boolean(key)))];

/**
 * Non-admin members cannot call `/api/users` or `/api/user` lookups. Seed synthetic labels
 * synchronously so user columns, filter chips, details, and action labels never spin or show UUIDs.
 */
export const seedRestrictedUsers = (ctx: CrudContext, pending: ApiEntity[]) => {
  if (!ctx.restrictUserPicker) return;
  const missing = collectMissingRelationIds(pending, ctx.resource.fields, ctx.relations).users;
  if (!missing || missing.length === 0) return;
  const fallbackUsers: ApiEntity[] = missing.map(id => (
    id === ctx.session?.sub
      ? { id, name: ctx.session.login, login: ctx.session.login }
      : { id, name: 'Team member' }
  ));
  ctx.relations.users = mergeRelationRecords(ctx.relations.users ?? [], fallbackUsers);
  const tried = ctx.attempted.users ??= new Set();
  missing.forEach(id => tried.add(id));
};

export const renderOptions = (ctx: CrudContext, key: ResourceKey) => {
  for (const field of ctx.fields.filter(candidate => candidate.relation === key)) {
    const control = ctx.fieldControl(field.name) as HTMLSelectElement;
    // The current control value is authoritative: it holds the prefilled value until the user
    // changes it, and an explicit clear ("Select …") must stay cleared after later searches.
    const selectedId = control.value;
    const choices = withSelectedRelationOption(ctx.options[key] ?? [], selectedId, ctx.relations[key] ?? []);
    control.replaceChildren(
      new Option(`Select ${field.label.toLowerCase()}`, ''),
      ...choices.map(item => new Option(displayEntityLabel(item), String(item.id))),
    );
    control.value = selectedId;
  }
};

export const loadMissingLabels = async (ctx: CrudContext, signal: AbortSignal) => {
  const pending = [...ctx.items, { ...ctx.state.filters }, ...(ctx.selected ? [ctx.selected] : [])];
  seedRestrictedUsers(ctx, pending);
  const missing = collectMissingRelationIds(pending, ctx.resource.fields, ctx.relations);
  if (ctx.restrictUserPicker) delete missing.users;
  await Promise.all(Object.entries(missing).map(async ([key, ids]) => {
    const found = await webApiClient.lookup(key as ResourceKey, ids ?? [], signal).catch(() => null);
    if (signal.aborted || found === null) return;
    ctx.relations[key as ResourceKey] = mergeRelationRecords(ctx.relations[key as ResourceKey] ?? [], found);
    const tried = ctx.attempted[key as ResourceKey] ??= new Set();
    (ids ?? []).forEach(id => tried.add(id));
  }));
  if (signal.aborted) return;
  ctx.render();
  if (ctx.formDialog.open) relationKeys(ctx).forEach(key => renderOptions(ctx, key));
};

export const abortRelationSearches = (ctx: CrudContext) => {
  for (const search of Object.values(ctx.relationSearches)) search?.controller.abort();
  for (const timer of ctx.relationTimers.values()) clearTimeout(timer);
  ctx.relationTimers.clear();
};

/** Pickers list options alphabetically when the related record has a name or description. */
const optionSort = (key: ResourceKey) => {
  const field = findResource(key).displayField;
  return field === 'id' ? undefined : { column: toSortColumn(field), order: 'ASC' as const };
};

export const loadOptions = async (ctx: CrudContext, container: HTMLElement, mode: 'search' | 'more' = 'search') => {
  const key = container.dataset.relation as ResourceKey;
  const searchRow = container.querySelector<HTMLElement>('[data-relation-search]')!;
  const statusElement = container.querySelector<HTMLElement>('[data-relation-status]')!;
  const errorElement = container.querySelector<HTMLElement>('[data-relation-error]')!;
  const more = container.querySelector<HTMLButtonElement>('[data-action="more"]')!;
  errorElement.textContent = '';

  if (key === 'users' && ctx.restrictUserPicker) {
    ctx.options.users = ctx.currentUser ? [ctx.currentUser] : [];
    more.hidden = true;
    searchRow.hidden = true;
    statusElement.textContent = '';
    renderOptions(ctx, key);
    return;
  }

  const previous = ctx.relationSearches[key];
  const continuing = mode === 'more' && previous !== undefined;
  const search: RelationSearch = {
    controller: new AbortController(),
    query: continuing ? previous.query : container.querySelector<HTMLInputElement>('[data-query]')!.value.trim(),
    page: continuing ? previous.page : 0,
  };
  previous?.controller.abort();
  ctx.relationSearches[key] = search;
  const nextPage = search.page + 1;
  statusElement.textContent = 'Loading options…';
  try {
    const result = await webApiClient.list(key, nextPage, RELATION_PAGE_SIZE, search.controller.signal, search.query, { sort: optionSort(key) });
    if (search.controller.signal.aborted || ctx.lifetime.signal.aborted || ctx.relationSearches[key] !== search) return;
    search.page = nextPage;
    const loaded = result.items ?? [];
    ctx.options[key] = nextPage === 1 ? loaded : mergeRelationRecords(ctx.options[key] ?? [], loaded);
    ctx.relations[key] = mergeRelationRecords(ctx.relations[key] ?? [], loaded);
    const totalOptions = result.totalCount ?? ctx.options[key]!.length;
    const partial = nextPage * RELATION_PAGE_SIZE < totalOptions;
    more.hidden = !partial;
    // The filter only appears when the full list is longer than one page, or a filter is active.
    searchRow.hidden = totalOptions <= RELATION_PAGE_SIZE && !search.query;
    statusElement.textContent = search.query
      ? `${ctx.options[key]!.length} of ${totalOptions} options match “${search.query}”.`
      : partial ? `${ctx.options[key]!.length} of ${totalOptions} options loaded. Filter to find others.` : '';
    renderOptions(ctx, key);
    ctx.render();
  } catch (error) {
    if (search.controller.signal.aborted || ctx.lifetime.signal.aborted || ctx.relationSearches[key] !== search) return;
    statusElement.textContent = '';
    errorElement.textContent = messageOf(error, 'Unable to load options.');
  }
};

export const configureRelationPickers = (ctx: CrudContext) => {
  for (const container of ctx.root.querySelectorAll<HTMLElement>('[data-relation]')) {
    const restricted = container.dataset.relation === 'users' && ctx.restrictUserPicker;
    const note = container.querySelector<HTMLElement>('[data-relation-note]')!;
    note.hidden = !restricted;
    note.textContent = restricted ? 'Only your own account is listed: the team member directory requires administrator access.' : '';
    const input = container.querySelector<HTMLInputElement>('[data-query]')!;
    input.addEventListener('input', () => {
      clearTimeout(ctx.relationTimers.get(container));
      ctx.relationTimers.set(container, setTimeout(() => void loadOptions(ctx, container), SEARCH_DEBOUNCE_MS));
    }, { signal: ctx.lifetime.signal });
    // Enter filters instead of submitting the surrounding form.
    input.addEventListener('keydown', event => {
      if (event.key !== 'Enter') return;
      event.preventDefault();
      clearTimeout(ctx.relationTimers.get(container));
      void loadOptions(ctx, container);
    }, { signal: ctx.lifetime.signal });
  }
};
