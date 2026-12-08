import { isIsoDate, todayUtc, utcDayOf } from './utc-date';

describe('utc-date', () => {
  it('todayUtc uses the UTC calendar day', () => {
    expect(todayUtc(new Date('2026-12-10T23:30:00-05:00'))).toBe('2026-12-11');
  });

  it('utcDayOf returns the UTC day of a timestamp', () => {
    expect(utcDayOf('2026-12-10T23:30:00Z')).toBe('2026-12-10');
    expect(utcDayOf('2026-12-11T00:00:00Z')).toBe('2026-12-11');
  });

  it('isIsoDate accepts only YYYY-MM-DD dates', () => {
    expect(isIsoDate('2026-12-10')).toBe(true);
    expect(isIsoDate('2026-13-40')).toBe(false);
    expect(isIsoDate('10.12.2026')).toBe(false);
    expect(isIsoDate(undefined)).toBe(false);
  });
});
