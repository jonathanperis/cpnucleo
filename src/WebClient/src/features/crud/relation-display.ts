import type { ApiEntity, FieldMetadata, ResourceKey, ResourceMetadata } from '~/lib/api/types';

export type RelationRecords = Partial<Record<ResourceKey, ApiEntity[]>>;

const timestampFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' });

export const formatValue = (value: unknown): string => {
  if (value === null || value === undefined || value === '') return '—';
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(value)) {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? value : timestampFormat.format(date);
  }
  return String(value);
};

const nonEmptyString = (value: unknown): string => typeof value === 'string' && value.trim() ? value.trim() : '';

export const mergeRelationRecords = (existing: ApiEntity[], incoming: ApiEntity[]): ApiEntity[] => {
  const existingIds = new Set(existing.map((entity) => String(entity.id ?? '')));
  return [...existing, ...incoming.filter((entity) => !existingIds.has(String(entity.id ?? '')))];
};

export const displayEntityLabel = (entity: ApiEntity | undefined): string => {
  if (!entity) return '—';
  const name = nonEmptyString(entity.name);
  const description = nonEmptyString(entity.description);
  const login = nonEmptyString(entity.login);
  if (name && description && description !== name) return `${name} — ${description}`;
  if (name && login && login !== name) return `${name} (${login})`;
  return formatValue(name || description || login || entity.id);
};

export const displayFieldValue = (value: unknown, relation: ResourceKey | undefined, relations: RelationRecords): string => {
  if (!relation) return formatValue(value);
  const related = relations[relation]?.find((entity) => String(entity.id ?? '') === String(value ?? ''));
  return related ? displayEntityLabel(related) : formatValue(value);
};

const calendarDayFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' });

/** Field text for lists and details; date-only fields show the UTC calendar day the form edits. */
export const displayFieldText = (field: FieldMetadata, value: unknown, relations: RelationRecords): string => {
  if (field.type === 'date' && typeof value === 'string') {
    const date = new Date(value);
    if (!Number.isNaN(date.getTime())) return calendarDayFormat.format(date);
  }
  return displayFieldValue(value, field.relation, relations);
};

export const collectMissingRelationIds = (items: ApiEntity[], fields: FieldMetadata[], relations: RelationRecords): Partial<Record<ResourceKey, string[]>> => {
  const missing: Partial<Record<ResourceKey, string[]>> = {};

  for (const field of fields) {
    if (!field.relation) continue;
    const loadedIds = new Set((relations[field.relation] ?? []).map((entity) => String(entity.id ?? '')));
    const missingIds = new Set<string>();

    for (const item of items) {
      const value = item[field.name];
      if (value === null || value === undefined || value === '') continue;
      const id = String(value);
      if (!loadedIds.has(id)) missingIds.add(id);
    }

    if (missingIds.size > 0) missing[field.relation] = [...missingIds];
  }

  return missing;
};

const MAX_RECORD_LABEL_LENGTH = 80;

/**
 * Human label for a record, used for distinct accessible names on per-row actions. Link records
 * without their own display field are described by their related labels.
 */
export const recordLabel = (resource: ResourceMetadata, item: ApiEntity, relations: RelationRecords): string => {
  const own = resource.displayField !== 'id' ? nonEmptyString(item[resource.displayField]) : '';
  const related = resource.fields
    .filter((field) => field.relation && field.table)
    .map((field) => {
      const value = item[field.name];
      if (value === null || value === undefined || value === '') return '';
      const record = relations[field.relation!]?.find((entity) => String(entity.id ?? '') === String(value));
      return record ? displayEntityLabel(record) : '';
    })
    .filter(Boolean);
  const label = own || related.join(' / ') || resource.label;
  return label.length > MAX_RECORD_LABEL_LENGTH ? `${label.slice(0, MAX_RECORD_LABEL_LENGTH - 1)}…` : label;
};
