import { ApiError, type FieldErrors } from '~/lib/api/http-client';
import { recordHref } from '~/lib/api/resource-metadata';
import type { ApiEntity, FieldMetadata } from '~/lib/api/types';
import { webApiClient } from '~/lib/api/webapi-client';
import { createIcon } from '~/lib/icons';
import { showToast } from '~/lib/ui/toast';
import { formatFormFieldValue, serializeFormValue, withSelectedRelationOption } from './crud-field-values';
import { abortRelationSearches, loadOptions } from './crud-relations';
import { cellContent } from './crud-table';
import {
  linkedRelations,
  messageOf,
  onBackdropClick,
  restoreFocusTarget,
  setDescribedBy,
  type ConfirmOptions,
  type CrudContext,
} from './crud-types';
import { DEFAULT_SORT_FIELD } from './list-state';
import { displayEntityLabel, recordLabel } from './relation-display';

/** Resolves true only when the user confirms in the styled dialog (Escape and Cancel decline). */
export const confirmAction = (ctx: CrudContext, message: string, { title = `Delete ${ctx.singular}?`, accept = 'Delete' }: ConfirmOptions = {}) =>
  new Promise<boolean>(resolve => {
    ctx.query<HTMLElement>('[data-confirm-title]').textContent = title;
    ctx.query<HTMLElement>('[data-confirm-message]').textContent = message;
    ctx.query<HTMLElement>('[data-confirm-accept]').textContent = accept;
    ctx.confirmDialog.returnValue = '';
    ctx.confirmDialog.addEventListener('close', () => resolve(ctx.confirmDialog.returnValue === 'confirm'), { once: true });
    ctx.confirmDialog.showModal();
    ctx.query<HTMLButtonElement>('[data-confirm-cancel]').focus();
  });

const clearFieldErrors = (ctx: CrudContext) => {
  ctx.formAlert.hidden = true;
  for (const field of ctx.fields) {
    const control = ctx.fieldControl(field.name);
    const message = ctx.fieldError(field.name);
    control.removeAttribute('aria-invalid');
    if (!message) continue;
    message.textContent = '';
    message.hidden = true;
    setDescribedBy(control, message.id, false);
  }
};

/** Marks matching controls invalid with an associated description; returns unmatched messages. */
const markFieldErrors = (ctx: CrudContext, errors: FieldErrors): string[] => {
  const unmatched: string[] = [];
  let first: HTMLElement | undefined;
  for (const [key, messages] of Object.entries(errors)) {
    const field = ctx.fields.find(candidate => candidate.name.toLowerCase() === key.toLowerCase());
    const message = field && ctx.fieldError(field.name);
    if (!field || !message) { unmatched.push(...messages); continue; }
    const control = ctx.fieldControl(field.name);
    control.setAttribute('aria-invalid', 'true');
    message.textContent = messages.join(' ');
    message.hidden = false;
    setDescribedBy(control, message.id, true);
    first ??= control;
  }
  first?.focus();
  return unmatched;
};

const failForm = (ctx: CrudContext, error: unknown) => {
  if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) markFieldErrors(ctx, error.fieldErrors);
  ctx.formAlert.textContent = messageOf(error);
  ctx.formAlert.hidden = false;
};

const defaultValue = (ctx: CrudContext, field: FieldMetadata, item: ApiEntity | null) => {
  if (item) return formatFormFieldValue(item[field.name], field.type);
  // A filtered list ("tasks of this project") prefills the same relation for new records.
  const filtered = ctx.state.filters[field.name as keyof typeof ctx.state.filters];
  if (filtered) return filtered;
  // New calendar items belong to the signed-in user; non-admins can only pick themselves.
  if (field.relation === 'users' && ctx.currentUser && (ctx.resource.key === 'appointments' || ctx.restrictUserPicker)) return String(ctx.currentUser.id);
  return '';
};

const formSnapshot = (ctx: CrudContext) => JSON.stringify(ctx.fields.map(field => ctx.fieldControl(field.name).value));
export const formIsDirty = (ctx: CrudContext) => ctx.formDialog.open && formSnapshot(ctx) !== ctx.initialFormValues;

const fillForm = (ctx: CrudContext, item: ApiEntity | null) => {
  ctx.form.reset();
  clearFieldErrors(ctx);
  for (const field of ctx.fields) {
    const control = ctx.fieldControl(field.name);
    control.required = Boolean(field.required || (!item && field.requiredOnCreate));
    const value = defaultValue(ctx, field, item);
    if (field.relation) {
      const select = control as HTMLSelectElement;
      const choices = withSelectedRelationOption(ctx.options[field.relation] ?? [], value, ctx.relations[field.relation] ?? []);
      select.replaceChildren(new Option(`Select ${field.label.toLowerCase()}`, ''), ...choices.map(choice => new Option(displayEntityLabel(choice), String(choice.id))));
    }
    control.value = value;
  }
  ctx.initialFormValues = formSnapshot(ctx);
};

export const openForm = (ctx: CrudContext, item: ApiEntity | null, trigger?: HTMLButtonElement) => {
  abortRelationSearches(ctx);
  ctx.selected = item;
  ctx.alert.hidden = true;
  ctx.focusReturn = trigger ? { action: trigger.dataset.action, id: trigger.dataset.id } : null;
  ctx.restoreFocusAfterRowsChange = false;
  ctx.query<HTMLElement>('[data-form-title]').textContent = item ? `Edit ${recordLabel(ctx.resource, item, ctx.relations)}` : `New ${ctx.singular}`;
  ctx.query<HTMLElement>('[data-submit="another"]').hidden = Boolean(item);
  fillForm(ctx, item);
  if (!ctx.formDialog.open) ctx.formDialog.showModal();
  for (const container of ctx.root.querySelectorAll<HTMLElement>('[data-relation]')) {
    container.querySelector<HTMLInputElement>('[data-query]')!.value = '';
    void loadOptions(ctx, container);
  }
  ctx.form.querySelector<HTMLElement>('input:not([type="search"]), select, textarea')?.focus();
};

export const closeForm = (ctx: CrudContext) => {
  abortRelationSearches(ctx);
  if (ctx.formDialog.open) ctx.formDialog.close();
  ctx.selected = null;
  clearFieldErrors(ctx);
  restoreFocusTarget(ctx);
};

/** Closes the form, asking first when it holds unsaved changes. */
export const requestCloseForm = async (ctx: CrudContext) => {
  if (formIsDirty(ctx) && !await confirmAction(ctx, 'Your changes to this form will be lost.', { title: 'Discard unsaved changes?', accept: 'Discard' })) {
    ctx.form.querySelector<HTMLElement>('input:not([type="search"]), select, textarea')?.focus();
    return;
  }
  closeForm(ctx);
};

const validateDateRange = (ctx: CrudContext, data: FormData): boolean => {
  if (!ctx.resource.dateRange) return true;
  const { start, end } = ctx.resource.dateRange;
  const startValue = String(data.get(start) ?? '');
  const endValue = String(data.get(end) ?? '');
  if (!startValue || !endValue || endValue >= startValue) return true;
  const startLabel = ctx.fields.find(field => field.name === start)?.label.toLowerCase() ?? start;
  const endLabel = ctx.fields.find(field => field.name === end)?.label ?? end;
  const message = `${endLabel} must be on or after the ${startLabel}.`;
  markFieldErrors(ctx, { [end]: [message] });
  failForm(ctx, new Error(message));
  return false;
};

export const showDetails = (ctx: CrudContext, item: ApiEntity) => {
  const detailFields = ctx.query<HTMLElement>('[data-detail-fields]');
  detailFields.replaceChildren();
  for (const field of ctx.resource.fields.filter(candidate => candidate.type !== 'password')) {
    const row = document.createElement('div');
    row.className = 'grid gap-1 py-3 text-sm sm:grid-cols-3 sm:gap-4';
    const term = document.createElement('dt');
    term.className = 'text-subtle';
    term.textContent = field.label;
    const value = document.createElement('dd');
    value.className = field.type === 'guid' && !field.relation ? 'break-all font-mono text-[0.8125rem] text-muted sm:col-span-2' : 'break-words sm:col-span-2';
    const content = cellContent(ctx, field, item[field.name]);
    if (content.href) {
      const link = document.createElement('a');
      link.href = content.href;
      link.className = 'table-link';
      link.textContent = content.text;
      value.append(link);
    } else {
      value.textContent = content.state === 'pending' ? 'Loading…' : content.text;
    }
    row.append(term, value);
    detailFields.append(row);
  }
  const actions = ctx.query<HTMLElement>('[data-detail-actions]');
  actions.replaceChildren();
  if (linkedRelations.has(ctx.resource.key)) {
    const open = document.createElement('a');
    open.href = recordHref(ctx.resource.key, String(item.id));
    open.className = 'btn btn-secondary';
    open.textContent = `Open ${ctx.singular} page`;
    actions.append(open);
  }
  if (ctx.canWrite) {
    const edit = document.createElement('button');
    edit.type = 'button';
    edit.dataset.action = 'edit-from-details';
    edit.dataset.id = String(item.id);
    edit.className = 'btn btn-primary';
    edit.append(createIcon('pencil'), document.createTextNode('Edit'));
    actions.append(edit);
  }
  actions.hidden = actions.childElementCount === 0;
  ctx.dialog.showModal();
};

export const installModalHandlers = (ctx: CrudContext) => {
  ctx.form.addEventListener('submit', async event => {
    event.preventDefault();
    clearFieldErrors(ctx);
    ctx.alert.hidden = true;
    if (!ctx.form.reportValidity()) return;
    const submitter = (event as SubmitEvent).submitter as HTMLButtonElement | null;
    const addAnother = submitter?.dataset.submit === 'another' && !ctx.selected;
    const buttons = [...ctx.form.querySelectorAll<HTMLButtonElement>('[type="submit"]')];
    if (buttons.some(button => button.disabled)) return;
    const data = new FormData(ctx.form);
    if (!validateDateRange(ctx, data)) return;
    const pressed = submitter ?? buttons.at(-1)!;
    const pressedText = pressed.textContent;
    buttons.forEach(button => { button.disabled = true; });
    pressed.textContent = 'Saving…';
    const editing = ctx.selected;
    try {
      const payload: Record<string, unknown> = {};
      for (const field of ctx.fields) {
        const value = String(data.get(field.name) ?? '');
        if (value === '' && ['guid', 'number', 'date', 'datetime-local', 'password'].includes(field.type)) continue;
        payload[field.name] = serializeFormValue(value, field.type);
      }
      if (ctx.resource.key === 'projects' && editing) payload.expectedVersion = editing.updatedAt ?? editing.createdAt;
      let savedId: string;
      if (editing?.id) {
        await webApiClient.update(ctx.resource.key, editing.id, payload);
        savedId = editing.id;
      } else {
        savedId = crypto.randomUUID();
        await webApiClient.create(ctx.resource.key, { id: savedId, ...payload });
      }
      if (ctx.lifetime.signal.aborted) return;
      ctx.highlight(savedId);
      const name = String(payload[ctx.resource.displayField] ?? '').trim();
      const link = !editing && linkedRelations.has(ctx.resource.key) ? { label: 'Open', href: recordHref(ctx.resource.key, savedId) } : undefined;
      showToast(editing ? `Changes to ${name ? `“${name}”` : `the ${ctx.singular}`} saved.` : `${ctx.resource.label} ${name ? `“${name}” ` : ''}created.`, { link });
      // New records sort first by default: show page 1 so the new row is visible.
      if (!editing && ctx.state.sort === DEFAULT_SORT_FIELD && ctx.state.order === 'desc' && ctx.state.page !== 1) {
        ctx.state.page = 1;
        ctx.syncUrl();
      }
      if (addAnother) {
        fillForm(ctx, null);
        ctx.form.querySelector<HTMLElement>('input:not([type="search"]), select, textarea')?.focus();
      } else {
        closeForm(ctx);
      }
      ctx.refresh();
    } catch (error) {
      if (ctx.lifetime.signal.aborted) return;
      if (ctx.resource.key === 'projects' && editing?.id && error instanceof ApiError && error.status === 409) {
        // Keep the user's edits but adopt the stored version, so the conflict is visible once and an
        // intentional second save replaces the other change instead of failing forever.
        try {
          const latest = await webApiClient.get<ApiEntity>(ctx.resource.key, String(editing.id), ctx.lifetime.signal);
          ctx.selected = { ...editing, updatedAt: latest.updatedAt, createdAt: latest.createdAt };
          failForm(ctx, new ApiError(409, `${error.message} The latest version was loaded: your edits are kept, and saving again replaces the other change.`));
          return;
        } catch { /* fall back to the original conflict message */ }
      }
      failForm(ctx, error);
    } finally {
      buttons.forEach(button => { button.disabled = false; });
      pressed.textContent = pressedText;
    }
  }, { signal: ctx.lifetime.signal });

  // A click on the backdrop (both mousedown and click on the dialog element itself) dismisses it.
  for (const modal of [ctx.dialog, ctx.confirmDialog]) onBackdropClick(modal, () => modal.close(), ctx.lifetime.signal);
  onBackdropClick(ctx.formDialog, () => { void requestCloseForm(ctx); }, ctx.lifetime.signal);
  ctx.formDialog.addEventListener('cancel', event => { event.preventDefault(); void requestCloseForm(ctx); }, { signal: ctx.lifetime.signal });
  ctx.query<HTMLButtonElement>('[data-confirm-accept]').addEventListener('click', () => ctx.confirmDialog.close('confirm'), { signal: ctx.lifetime.signal });
  ctx.query<HTMLButtonElement>('[data-confirm-cancel]').addEventListener('click', () => ctx.confirmDialog.close('cancel'), { signal: ctx.lifetime.signal });
  window.addEventListener('beforeunload', event => { if (formIsDirty(ctx)) event.preventDefault(); }, { signal: ctx.lifetime.signal });
};
