// GENERATED from web/src/content — do not edit; run tools/backend/sync-content-validator.py
/** Stable object order for comparing imported JSON, matching seed-dev.py. */
export function canonicalJson(value: unknown): string {
  return JSON.stringify(value, (_, item) =>
    item && typeof item === 'object' && !Array.isArray(item)
      ? Object.fromEntries(Object.keys(item).sort().map((key) => [key, item[key]]))
      : item)
}
