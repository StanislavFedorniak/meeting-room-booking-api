const hourMs = 60 * 60 * 1000;
const amountPattern = /^\d+(\.\d{1,2})?$/;
const currencyPattern = /^[A-Za-z]{3}$/;

export function isAmount(value: string): boolean {
  return amountPattern.test(value.trim()) && Number(value) > 0;
}

export function isCurrencyCode(value: string): boolean {
  return currencyPattern.test(value.trim());
}

/**
 * Price of a booking as the API computes it: price per hour × hours, rounded to cents half to even.
 * Returns `undefined` when the period is empty or invalid.
 */
export function bookingPriceEur(
  pricePerHourEur: number,
  startIso: string,
  endIso: string,
): number | undefined {
  const durationMs = Date.parse(endIso) - Date.parse(startIso);
  if (!(durationMs > 0)) {
    return undefined;
  }

  return roundHalfToEven((pricePerHourEur * durationMs) / hourMs);
}

export function formatEur(amount: number): string {
  return `${amount.toFixed(2)} EUR`;
}

function roundHalfToEven(value: number): number {
  const cents = Number((value * 100).toFixed(6));
  const floor = Math.floor(cents);
  const fraction = cents - floor;
  const isHalf = Math.abs(fraction - 0.5) < 1e-6;
  const rounded = isHalf ? (floor % 2 === 0 ? floor : floor + 1) : Math.round(cents);
  return rounded / 100;
}
