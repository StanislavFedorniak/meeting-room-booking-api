import {
  isIsoDate,
  overlapsUtcDay,
  todayUtc,
  utcDayOf,
  utcInputToIso,
  utcTimeOf,
} from './utc-date';

describe('utc-date', () => {
  it('todayUtc uses the UTC calendar day', () => {
    expect(todayUtc(new Date('2026-12-10T23:30:00-05:00'))).toBe('2026-12-11');
  });

  it('utcDayOf returns the UTC day of a timestamp', () => {
    expect(utcDayOf('2026-12-10T23:30:00Z')).toBe('2026-12-10');
    expect(utcDayOf('2026-12-11T00:00:00Z')).toBe('2026-12-11');
  });

  it('utcTimeOf returns the UTC time of a timestamp', () => {
    expect(utcTimeOf('2026-12-10T23:30:45.123Z')).toBe('23:30');
    expect(utcTimeOf('2026-12-11T01:05:00+02:00')).toBe('23:05');
  });

  it('isIsoDate accepts only YYYY-MM-DD dates', () => {
    expect(isIsoDate('2026-12-10')).toBe(true);
    expect(isIsoDate('2026-13-40')).toBe(false);
    expect(isIsoDate('10.12.2026')).toBe(false);
    expect(isIsoDate(undefined)).toBe(false);
  });

  it('utcInputToIso treats a datetime-local value as UTC', () => {
    expect(utcInputToIso('2026-12-10T09:00')).toBe('2026-12-10T09:00:00Z');
    expect(utcInputToIso('2026-12-10T09:00:45')).toBe('2026-12-10T09:00:00Z');
  });

  it('overlapsUtcDay includes bookings that touch any part of the UTC day', () => {
    const date = '2026-12-10';

    expect(overlapsUtcDay('2026-12-10T09:00:00Z', '2026-12-10T10:00:00Z', date)).toBe(true);
    expect(overlapsUtcDay('2026-12-09T23:00:00Z', '2026-12-10T01:00:00Z', date)).toBe(true);
    expect(overlapsUtcDay('2026-12-10T23:00:00Z', '2026-12-11T01:00:00Z', date)).toBe(true);
  });

  it('overlapsUtcDay excludes bookings that only touch the day boundaries', () => {
    const date = '2026-12-10';

    expect(overlapsUtcDay('2026-12-09T23:00:00Z', '2026-12-10T00:00:00Z', date)).toBe(false);
    expect(overlapsUtcDay('2026-12-11T00:00:00Z', '2026-12-11T01:00:00Z', date)).toBe(false);
  });
});
