import { getSessionClaims, type SessionClaims } from '~/lib/api/http-client';
import { recordHref, resourceMetadata } from '~/lib/api/resource-metadata';
import type { ApiEntity, ResourceMetadata } from '~/lib/api/types';
import { webApiClient } from '~/lib/api/webapi-client';
import { createIcon, resourceIcons, type IconName } from '~/lib/icons';
import { navigation } from '~/lib/navigation';
import { displayEntityLabel } from '~/features/crud/relation-display';

export const SEARCH_DEBOUNCE_MS = 250;
export const RESULTS_PER_AREA = 5;
export const MIN_QUERY_LENGTH = 2;

interface PaletteResult {
  label: string;
  detail: string;
  href: string;
  icon: IconName;
}

interface PaletteGroup {
  id: string;
  heading: string;
  results: PaletteResult[];
}

/** Areas worth searching by text: link records (people on tasks…) have no text of their own. */
export const searchableResources = (session: SessionClaims | null): ResourceMetadata[] =>
  resourceMetadata.filter(resource => resource.displayField !== 'id' && (!resource.access.adminRead || session?.isAdmin === true));

const pageResults = (query: string): PaletteResult[] => {
  const needle = query.trim().toLowerCase();
  return navigation.flatMap(group => group.items
    .filter(item => !needle || item.label.toLowerCase().includes(needle))
    .map(item => ({ label: item.label, detail: group.name, href: item.href, icon: item.icon })));
};

/**
 * Ctrl/⌘+K search across pages and every readable work area. Records stream progressively as
 * each resource endpoint settles and respect the same access rules as the lists.
 */
export const mountCommandPalette = (dialog: HTMLDialogElement, session: SessionClaims | null = getSessionClaims()): (() => void) => {
  const input = dialog.querySelector<HTMLInputElement>('[data-palette-input]')!;
  const list = dialog.querySelector<HTMLElement>('[data-palette-results]')!;
  const status = dialog.querySelector<HTMLElement>('[data-palette-status]')!;
  const lifetime = new AbortController();
  let search = new AbortController();
  let timer: ReturnType<typeof setTimeout> | undefined;
  let active = 0;
  let previousFocus: HTMLElement | null = null;
  let downOnBackdrop = false;

  const links = () => [...list.querySelectorAll<HTMLAnchorElement>('a[data-palette-item]')];
  const highlight = (index: number) => {
    const items = links();
    input.setAttribute('aria-expanded', String(items.length > 0));
    if (items.length === 0) { input.removeAttribute('aria-activedescendant'); return; }
    active = (index + items.length) % items.length;
    items.forEach((item, position) => item.setAttribute('aria-selected', String(position === active)));
    input.setAttribute('aria-activedescendant', items[active].id);
    items[active].scrollIntoView?.({ block: 'nearest' });
  };

  const renderGroups = (groups: PaletteGroup[]) => {
    const activeHref = links()[active]?.getAttribute('href');
    list.replaceChildren();
    let index = 0;
    for (const group of groups.filter(candidate => candidate.results.length > 0)) {
      const section = document.createElement('div');
      section.setAttribute('role', 'group');
      const headingId = `palette-group-${group.id}`;
      section.setAttribute('aria-labelledby', headingId);

      const heading = document.createElement('div');
      heading.id = headingId;
      heading.className = 'eyebrow px-3 pb-1 pt-3';
      heading.setAttribute('role', 'presentation');
      heading.textContent = group.heading;
      section.append(heading);

      for (const result of group.results) {
        const link = document.createElement('a');
        link.href = result.href;
        link.id = `palette-option-${index++}`;
        link.dataset.paletteItem = '';
        link.setAttribute('role', 'option');
        link.className = 'palette-item';
        const text = document.createElement('span');
        text.className = 'min-w-0 flex-1 truncate';
        text.textContent = result.label;
        const detail = document.createElement('span');
        detail.className = 'flex-none text-xs text-subtle';
        detail.textContent = result.detail;
        link.append(createIcon(result.icon, 'size-4 flex-none text-subtle'), text, detail);
        section.append(link);
      }
      list.append(section);
    }
    const nextLinks = links();
    const preserved = activeHref ? nextLinks.findIndex(item => item.getAttribute('href') === activeHref) : -1;
    highlight(preserved >= 0 ? preserved : 0);
  };

  const formatFinalStatus = (query: string, count: number, failed: number, totalAreas: number) => {
    if (failed === totalAreas && count === 0) return 'Search is temporarily unavailable.';
    if (count === 0) {
      return failed > 0
        ? `No records found; ${failed} area${failed === 1 ? '' : 's'} unavailable.`
        : `No records match “${query.trim()}”.`;
    }
    const base = `${count} record${count === 1 ? '' : 's'} found.`;
    return failed > 0 ? `${base} (${failed} area${failed === 1 ? '' : 's'} unavailable)` : base;
  };

  const run = async (query: string) => {
    search.abort(); search = new AbortController();
    const signal = search.signal;
    const pages: PaletteGroup = { id: 'pages', heading: 'Pages', results: pageResults(query) };
    if (query.trim().length < MIN_QUERY_LENGTH) {
      renderGroups([pages]);
      status.textContent = query.trim() ? `Type at least ${MIN_QUERY_LENGTH} characters to search records.` : '';
      return;
    }
    renderGroups([pages]);
    const resources = searchableResources(session);
    const settledAreas: Array<PaletteGroup | undefined> = Array.from({ length: resources.length });
    let settled = 0;
    let failed = 0;
    let totalFound = 0;
    status.textContent = `Searching… (0/${resources.length})`;

    await Promise.all(resources.map(async (resource, position) => {
      try {
        const result = await webApiClient.list<ApiEntity>(resource.key, 1, RESULTS_PER_AREA, signal, query);
        if (signal.aborted || lifetime.signal.aborted) return;
        const results = (result.items ?? []).map(item => ({
          label: displayEntityLabel(item),
          detail: resource.label,
          href: recordHref(resource.key, String(item.id)),
          icon: resourceIcons[resource.key],
        }));
        settledAreas[position] = { id: resource.key, heading: resource.pluralLabel, results };
        totalFound += results.length;
      } catch {
        if (signal.aborted || lifetime.signal.aborted) return;
        failed += 1;
      }
      settled += 1;
      const groups = [pages, ...settledAreas.filter((group): group is PaletteGroup => Boolean(group))];
      renderGroups(groups);
      status.textContent = settled < resources.length
        ? `Searching… (${settled}/${resources.length}, ${totalFound} found)`
        : formatFinalStatus(query, totalFound, failed, resources.length);
    }));
  };

  const open = () => {
    if (dialog.open) return;
    previousFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    input.value = '';
    void run('');
    dialog.showModal();
    input.focus();
  };

  input.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(() => void run(input.value), SEARCH_DEBOUNCE_MS);
  }, { signal: lifetime.signal });
  input.addEventListener('keydown', event => {
    if (event.key === 'ArrowDown') { event.preventDefault(); highlight(active + 1); }
    else if (event.key === 'ArrowUp') { event.preventDefault(); highlight(active - 1); }
    else if (event.key === 'Enter') {
      const target = links()[active];
      if (target) { event.preventDefault(); target.click(); }
    }
    // A search field's first Escape would only clear the text; close the palette instead.
    else if (event.key === 'Escape') { event.preventDefault(); dialog.close(); }
  }, { signal: lifetime.signal });
  dialog.addEventListener('mousedown', event => { downOnBackdrop = event.target === dialog; }, { signal: lifetime.signal });
  dialog.addEventListener('click', event => {
    if (downOnBackdrop && event.target === dialog) dialog.close();
    downOnBackdrop = false;
  }, { signal: lifetime.signal });
  dialog.addEventListener('close', () => {
    clearTimeout(timer);
    search.abort();
    input.setAttribute('aria-expanded', 'false');
    if (previousFocus && previousFocus.isConnected) previousFocus.focus();
    previousFocus = null;
  }, { signal: lifetime.signal });
  document.addEventListener('keydown', event => {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      if (dialog.open) dialog.close(); else open();
    }
  }, { signal: lifetime.signal });
  for (const trigger of document.querySelectorAll('[data-open-palette]')) trigger.addEventListener('click', open, { signal: lifetime.signal });

  return () => { clearTimeout(timer); search.abort(); lifetime.abort(); };
};
