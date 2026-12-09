import { bookingPriceEur, formatEur, isAmount, isCurrencyCode } from './money';

describe('bookingPriceEur', () => {
  it('multiplies the hourly price by the duration', () => {
    expect(bookingPriceEur(25, '2026-12-14T10:00:00Z', '2026-12-14T11:30:00Z')).toBe(37.5);
  });

  it('rounds to cents half to even like the API', () => {
    expect(bookingPriceEur(0.25, '2026-12-14T10:00:00Z', '2026-12-14T10:06:00Z')).toBe(0.02);
    expect(bookingPriceEur(0.35, '2026-12-14T10:00:00Z', '2026-12-14T10:06:00Z')).toBe(0.04);
    expect(bookingPriceEur(25, '2026-12-14T10:00:00Z', '2026-12-14T10:20:00Z')).toBe(8.33);
  });

  it('returns undefined for an empty or invalid period', () => {
    expect(bookingPriceEur(25, '2026-12-14T11:00:00Z', '2026-12-14T10:00:00Z')).toBeUndefined();
    expect(bookingPriceEur(25, '2026-12-14T10:00:00Z', '2026-12-14T10:00:00Z')).toBeUndefined();
    expect(bookingPriceEur(25, '', '2026-12-14T10:00:00Z')).toBeUndefined();
  });
});

describe('isAmount', () => {
  it('accepts positive amounts with at most 2 decimals', () => {
    expect(isAmount('25')).toBe(true);
    expect(isAmount('1300.5')).toBe(true);
    expect(isAmount('0.01')).toBe(true);
  });

  it('rejects zero, negative, malformed and over-precise amounts', () => {
    for (const value of ['0', '0.00', '-5', '1,5', '1.234', 'abc', '']) {
      expect(isAmount(value)).toBe(false);
    }
  });
});

describe('isCurrencyCode', () => {
  it('accepts 3-letter codes in any case', () => {
    expect(isCurrencyCode('EUR')).toBe(true);
    expect(isCurrencyCode('uah')).toBe(true);
  });

  it('rejects other values', () => {
    for (const value of ['EU', 'EURO', 'E1R', '']) {
      expect(isCurrencyCode(value)).toBe(false);
    }
  });
});

describe('formatEur', () => {
  it('shows two decimals and the currency', () => {
    expect(formatEur(25)).toBe('25.00 EUR');
  });
});
