/** The part of Durable Object SQLite used here, so the same SQL runs on node:sqlite in unit tests. */
export type SqlValue = string | number | null;
export interface Sql {
  exec(query: string, ...params: SqlValue[]): { toArray(): Record<string, unknown>[] };
}
