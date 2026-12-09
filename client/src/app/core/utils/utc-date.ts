const isoDatePattern = /^\d{4}-\d{2}-\d{2}$/;

export function todayUtc(now: Date = new Date()): string {
  return now.toISOString().slice(0, 10);
}

export function utcDayOf(utcTimestamp: string): string {
  return new Date(utcTimestamp).toISOString().slice(0, 10);
}

export function utcTimeOf(utcTimestamp: string): string {
  return new Date(utcTimestamp).toISOString().slice(11, 16);
}

export function utcInputToIso(value: string): string {
  return `${value.slice(0, 16)}:00Z`;
}

export function overlapsUtcDay(startUtc: string, endUtc: string, date: string): boolean {
  const dayStart = Date.parse(`${date}T00:00:00Z`);
  const dayEnd = dayStart + 24 * 60 * 60 * 1000;
  return Date.parse(startUtc) < dayEnd && Date.parse(endUtc) > dayStart;
}

export function isIsoDate(value: string | undefined): value is string {
  return !!value && isoDatePattern.test(value) && !Number.isNaN(Date.parse(value));
}
