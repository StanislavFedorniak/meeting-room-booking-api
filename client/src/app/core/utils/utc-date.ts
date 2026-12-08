const isoDatePattern = /^\d{4}-\d{2}-\d{2}$/;

export function todayUtc(now: Date = new Date()): string {
  return now.toISOString().slice(0, 10);
}

export function utcDayOf(utcTimestamp: string): string {
  return new Date(utcTimestamp).toISOString().slice(0, 10);
}

export function isIsoDate(value: string | undefined): value is string {
  return !!value && isoDatePattern.test(value) && !Number.isNaN(Date.parse(value));
}
