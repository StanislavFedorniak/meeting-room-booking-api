import { maxLength, required, schema, validate } from '@angular/forms/signals';

import { utcInputToIso } from '../../core/utils/utc-date';

export const titleMaxLength = 200;

export interface BookingDraft {
  title: string;
  start: string;
  end: string;
}

export function defaultBookingDraft(date: string): BookingDraft {
  return { title: '', start: `${date}T09:00`, end: `${date}T10:00` };
}

export const bookingDraftSchema = schema<BookingDraft>((draft) => {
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
