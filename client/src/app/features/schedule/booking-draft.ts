import { apply, applyWhen, maxLength, required, schema, validate } from '@angular/forms/signals';

import { isAmount, isCurrencyCode } from '../../core/utils/money';
import { utcInputToIso } from '../../core/utils/utc-date';

export const titleMaxLength = 200;

export interface BookingDraft {
  title: string;
  start: string;
  end: string;
  amount: string;
  currency: string;
}

export function defaultBookingDraft(date: string): BookingDraft {
  return { title: '', start: `${date}T09:00`, end: `${date}T10:00`, amount: '', currency: 'EUR' };
}

const paymentSchema = schema<BookingDraft>((draft) => {
  required(draft.amount, { message: 'Amount is required for a paid room.' });
  validate(draft.amount, ({ value }) =>
    value() && !isAmount(value())
      ? { kind: 'amount', message: 'Enter a positive amount with at most 2 decimals.' }
      : undefined,
  );
  required(draft.currency, { message: 'Currency is required for a paid room.' });
  validate(draft.currency, ({ value }) =>
    value() && !isCurrencyCode(value())
      ? { kind: 'currency', message: 'Enter a 3-letter currency code, e.g. EUR.' }
      : undefined,
  );
});

const titleAndPeriodSchema = schema<BookingDraft>((draft) => {
  required(draft.title, { message: 'Title is required.' });
  validate(draft.title, ({ value }) =>
    value() && !value().trim() ? { kind: 'blank', message: 'Title cannot be blank.' } : undefined,
  );
  maxLength(draft.title, titleMaxLength, {
    message: `Title must be at most ${titleMaxLength} characters.`,
  });
  required(draft.start, { message: 'Start is required.' });
  required(draft.end, { message: 'End is required.' });
  validate(draft.end, ({ value, valueOf }) => {
    const start = valueOf(draft.start);
    const end = value();
    return start && end && Date.parse(utcInputToIso(end)) <= Date.parse(utcInputToIso(start))
      ? { kind: 'endNotAfterStart', message: 'End must be after start.' }
      : undefined;
  });
});

export function bookingDraftSchema(isPaidRoom: () => boolean) {
  return schema<BookingDraft>((draft) => {
    apply(draft, titleAndPeriodSchema);
    applyWhen(draft, isPaidRoom, paymentSchema);
  });
}
