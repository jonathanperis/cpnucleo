import type { SessionClaims } from '~/lib/api/http-client';
import type { ApiEntity, FieldMetadata, ResourceKey, ResourceMetadata } from '~/lib/api/types';
import { createIcon, type IconName } from '~/lib/icons';
import type { ListState } from './list-state';

export const RELATION_PAGE_SIZE = 100;
export const SEARCH_DEBOUNCE_MS = 300;
export const HIGHLIGHT_MS = 2400;
/** Relations whose records have their own page; their cells link there. */
export const linkedRelations = new Set<ResourceKey>(['projects', 'assignments']);

export interface RelationSearch {
  controller: AbortController;
  /** Query the page counter belongs to; "More" always continues this query. */
  query: string;
  /** Last page successfully loaded for `query` (0 while the first page is in flight). */
  page: number;
}

export interface FocusReturn {
  action?: string;
  id?: string;
}

export interface ConfirmOptions {
  title?: string;
  accept?: string;
}

export interface CellContent {
  text: string;
  href?: string;
  state: 'ready' | 'pending' | 'missing';
}

export interface CrudContext {
  root: HTMLElement;
  resource: ResourceMetadata;
  session: SessionClaims | null;
  fields: FieldMetadata[];
  plural: string;
  singular: string;
  isAdmin: boolean;
  canRead: boolean;
  canWrite: boolean;
  restrictUserPicker: boolean;
  currentUser: ApiEntity | null;
  form: HTMLFormElement;
  formDialog: HTMLDialogElement;
  alert: HTMLElement;
  formAlert: HTMLElement;
  dialog: HTMLDialogElement;
  confirmDialog: HTMLDialogElement;
  createButton: HTMLButtonElement;
  heading: HTMLElement;
  permissionNote: HTMLElement;
  searchInput: HTMLInputElement;
  selectAll: HTMLInputElement;
  lifetime: AbortController;
  relations: Partial<Record<ResourceKey, ApiEntity[]>>;
  attempted: Partial<Record<ResourceKey, Set<string>>>;
  options: Partial<Record<ResourceKey, ApiEntity[]>>;
  relationSearches: Partial<Record<ResourceKey, RelationSearch>>;
  relationTimers: Map<HTMLElement, ReturnType<typeof setTimeout>>;
  state: ListState;
  hiddenColumns: Set<string>;
  selectedIds: Set<string>;
  highlightIds: Set<string>;
  items: ApiEntity[];
  selected: ApiEntity | null;
  total: number;
  status: string;
  renderedRows: string;
  renderedPages: string;
  renderedSummary: string;
  focusReturn: FocusReturn | null;
  restoreFocusAfterRowsChange: boolean;
  initialFormValues: string;
  loaded: boolean;
  query: <T extends Element>(selector: string) => T;
  fieldControl: (name: string) => HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement;
  fieldError: (name: string) => HTMLElement | null;
  countLabel: (count: number) => string;
  syncUrl: () => void;
  fail: (error: unknown) => void;
  highlight: (id: string) => void;
  render: () => void;
  refresh: () => void;
}

export const messageOf = (error: unknown, fallback = 'Unable to complete the request.') =>
  (error instanceof Error ? error.message : fallback);

export const setDescribedBy = (control: Element, id: string, present: boolean) => {
  const ids = new Set((control.getAttribute('aria-describedby') ?? '').split(/\s+/).filter(Boolean));
  if (present) ids.add(id); else ids.delete(id);
  if (ids.size > 0) control.setAttribute('aria-describedby', [...ids].join(' '));
  else control.removeAttribute('aria-describedby');
};

export const hiddenWithinRoot = (root: HTMLElement, element: HTMLElement) => {
  for (let current: HTMLElement | null = element; current && current !== root; current = current.parentElement) {
    if (current.hidden) return true;
  }
  return false;
};

export const restoreFocusTarget = (ctx: CrudContext) => {
  const target = ctx.focusReturn?.action
    ? [...ctx.root.querySelectorAll<HTMLButtonElement>('button[data-action]')]
      .find(button => button.dataset.action === ctx.focusReturn!.action && (ctx.focusReturn!.id === undefined || button.dataset.id === ctx.focusReturn!.id))
    : undefined;
  const fallback = !hiddenWithinRoot(ctx.root, ctx.createButton) ? ctx.createButton : ctx.heading;
  (target && !hiddenWithinRoot(ctx.root, target) ? target : fallback).focus();
};

export const actionButton = (icon: IconName, title: string, action: string, id: string, accessibleName: string, tone = '') => {
  const button = document.createElement('button');
  button.type = 'button';
  button.dataset.action = action;
  button.dataset.id = id;
  button.title = title;
  button.setAttribute('aria-label', accessibleName);
  button.className = `btn btn-ghost btn-icon ${tone}`;
  button.append(createIcon(icon));
  return button;
};

/** Closes a modal only when both mousedown and click land on the backdrop itself. */
export const onBackdropClick = (modal: HTMLDialogElement, close: () => void, signal: AbortSignal) => {
  let downOnBackdrop = false;
  modal.addEventListener('mousedown', event => { downOnBackdrop = event.target === modal; }, { signal });
  modal.addEventListener('click', event => {
    if (downOnBackdrop && event.target === modal) close();
    downOnBackdrop = false;
  }, { signal });
};
