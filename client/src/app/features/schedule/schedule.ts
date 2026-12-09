import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FieldTree, ValidationError, form, submit } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { finalize, firstValueFrom, switchMap } from 'rxjs';

import { Booking, PaymentOutcome } from '../../core/models/booking';
import { BookingsService } from '../../core/services/bookings-service';
import { RoomsService } from '../../core/services/rooms-service';
import { errorMessage, problemFieldErrors } from '../../core/utils/error-message';
import { bookingPriceEur, formatEur } from '../../core/utils/money';
import {
  isIsoDate,
  overlapsUtcDay,
  todayUtc,
  utcDayOf,
  utcInputToIso,
  utcTimeOf,
} from '../../core/utils/utc-date';
import { BookingDraft, bookingDraftSchema, defaultBookingDraft } from './booking-draft';
import { BookingForm } from './components/booking-form/booking-form';
import { BookingAction, BookingTable } from './components/booking-table/booking-table';
import { ScheduleFilters } from './components/schedule-filters/schedule-filters';

@Component({
  selector: 'app-schedule',
  imports: [BookingForm, BookingTable, ScheduleFilters],
  templateUrl: './schedule.html',
})
export class Schedule {
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly roomsService = inject(RoomsService);
  private readonly bookingsService = inject(BookingsService);

  readonly roomId = input<string>();
  readonly date = input<string>();

  protected readonly rooms = rxResource({ stream: () => this.roomsService.getRooms() });
  protected readonly roomList = computed(() => (this.rooms.hasValue() ? this.rooms.value() : []));

  protected readonly selectedRoomId = computed(() => {
    const rooms = this.roomList();
    const requestedId = Number(this.roomId());
    return rooms.some((room) => room.id === requestedId) ? requestedId : rooms[0]?.id;
  });

  protected readonly selectedDate = computed(() => {
    const date = this.date();
    return isIsoDate(date) ? date : todayUtc();
  });

  protected readonly bookings = rxResource({
    params: () => {
      const roomId = this.selectedRoomId();
      return roomId === undefined ? undefined : { roomId, date: this.selectedDate() };
    },
    stream: ({ params }) => this.bookingsService.getRoomSchedule(params.roomId, params.date),
  });

  protected readonly roomsError = computed(() => {
    const error = this.rooms.error();
    return error ? errorMessage(error) : undefined;
  });

  protected readonly bookingsError = computed(() => {
    const error = this.bookings.error();
    return error ? errorMessage(error) : undefined;
  });

  private readonly selectedRoom = computed(() =>
    this.roomList().find((room) => room.id === this.selectedRoomId()),
  );
  protected readonly selectedRoomName = computed(() => this.selectedRoom()?.name);
  protected readonly selectedRoomIsPaid = computed(() => this.selectedRoom()?.isPaid ?? false);

  private readonly draft = linkedSignal<string, BookingDraft>({
    source: this.selectedDate,
    computation: (date, previous) => ({
      ...defaultBookingDraft(date),
      title: previous?.value.title ?? '',
      amount: previous?.value.amount ?? '',
      currency: previous?.value.currency ?? 'EUR',
    }),
  });
  protected readonly bookingForm = form(
    this.draft,
    bookingDraftSchema(() => this.selectedRoomIsPaid()),
  );

  protected readonly priceEur = computed(() => {
    const pricePerHourEur = this.selectedRoom()?.pricePerHourEur;
    const { start, end } = this.draft();
    if (pricePerHourEur == null || !start || !end) {
      return undefined;
    }

    const price = bookingPriceEur(pricePerHourEur, utcInputToIso(start), utcInputToIso(end));
    return price === undefined ? undefined : formatEur(price);
  });

  private readonly selection = computed(() => ({
    roomId: this.selectedRoomId(),
    date: this.selectedDate(),
  }));
  protected readonly createError = linkedSignal<unknown, string | undefined>({
    source: this.selection,
    computation: () => undefined,
  });
  protected readonly createSuccess = linkedSignal<unknown, string | undefined>({
    source: this.selection,
    computation: () => undefined,
  });

  protected readonly busy = signal<BookingAction | undefined>(undefined);
  protected readonly actionResult = linkedSignal<
    unknown,
    { isError: boolean; message: string } | undefined
  >({
    source: this.selection,
    computation: () => undefined,
  });
  private readonly actionStatus = viewChild<ElementRef<HTMLElement>>('actionStatus');

  protected cancelBooking(booking: Booking): void {
    this.busy.set({ bookingId: booking.id, action: 'cancel' });
    this.actionResult.set(undefined);

    this.bookingsService
      .cancelBooking(booking.id)
      .pipe(finalize(() => this.busy.set(undefined)))
      .subscribe({
        next: () => {
          this.bookings.update((bookings) => bookings?.filter((item) => item.id !== booking.id));
          this.showActionResult(false, `Booking "${booking.title}" cancelled.`);
        },
        error: (error: unknown) =>
          this.showActionResult(true, `Could not cancel the booking. ${errorMessage(error)}`),
      });
  }

  protected simulatePayment({ booking, outcome }: { booking: Booking; outcome: PaymentOutcome }) {
    this.busy.set({ bookingId: booking.id, action: outcome });
    this.actionResult.set(undefined);

    this.bookingsService
      .getBooking(booking.id)
      .pipe(
        switchMap(({ payment }) => {
          if (!payment) {
            throw new Error('The booking has no payment to complete.');
          }
          return this.bookingsService.simulatePayment(payment, outcome);
        }),
        finalize(() => this.busy.set(undefined)),
      )
      .subscribe({
        next: (updated) => this.showPaymentResult(updated),
        error: (error: unknown) =>
          this.showActionResult(true, `Could not complete the payment. ${errorMessage(error)}`),
      });
  }

  private showPaymentResult(updated: Booking): void {
    const holdsSlot = updated.status === 'Confirmed' || updated.status === 'PendingPayment';
    this.bookings.update((bookings) =>
      holdsSlot
        ? bookings?.map((item) => (item.id === updated.id ? updated : item))
        : bookings?.filter((item) => item.id !== updated.id),
    );

    if (updated.status === 'Confirmed') {
      this.showActionResult(false, `Payment succeeded: booking "${updated.title}" is confirmed.`);
    } else if (updated.status === 'PaymentFailed') {
      this.showActionResult(
        true,
        `Payment failed: booking "${updated.title}" is not confirmed and its time slot is free again.`,
      );
    } else {
      this.showActionResult(true, `Booking "${updated.title}" is now ${updated.status}.`);
    }
  }

  private showActionResult(isError: boolean, message: string): void {
    this.actionResult.set({ isError, message });
    afterNextRender(() => this.actionStatus()?.nativeElement.focus(), {
      injector: this.injector,
    });
  }

  protected async createBooking(): Promise<void> {
    const roomId = this.selectedRoomId();
    if (roomId === undefined) {
      return;
    }

    this.createError.set(undefined);
    this.createSuccess.set(undefined);

    await submit(this.bookingForm, async (draftForm) => {
      const draft = draftForm().value();
      const isPaid = this.selectedRoomIsPaid();
      try {
        const booking = await firstValueFrom(
          this.bookingsService.createBooking({
            roomId,
            title: draft.title.trim(),
            start: utcInputToIso(draft.start),
            end: utcInputToIso(draft.end),
            amount: isPaid ? Number(draft.amount.trim()) : null,
            currency: isPaid ? draft.currency.trim().toUpperCase() : null,
          }),
        );
        this.showCreated(booking);
        draftForm().reset({ ...defaultBookingDraft(this.selectedDate()), currency: draft.currency });
        draftForm.title().focusBoundControl();
        return undefined;
      } catch (error: unknown) {
        return this.submissionErrors(draftForm, error);
      }
    });
  }

  private showCreated(booking: Booking): void {
    const isOnSelectedDay =
      booking.roomId === this.selectedRoomId() &&
      overlapsUtcDay(booking.startUtc, booking.endUtc, this.selectedDate());

    const created = isOnSelectedDay
      ? `Booking "${booking.title}" created.`
      : `Booking "${booking.title}" created for ${utcDayOf(booking.startUtc)} (UTC).`;
    const payment = booking.paymentDueAtUtc
      ? ` Pay for it by ${utcTimeOf(booking.paymentDueAtUtc)} UTC, otherwise it expires.`
      : '';

    if (isOnSelectedDay) {
      this.bookings.update((bookings) =>
        bookings
          ? [...bookings, booking].sort((a, b) => Date.parse(a.startUtc) - Date.parse(b.startUtc))
          : bookings,
      );
    }
    this.createSuccess.set(created + payment);
  }

  private submissionErrors(
    draftForm: FieldTree<BookingDraft>,
    error: unknown,
  ): ValidationError.WithOptionalFieldTree[] {
    const fields: Partial<Record<string, FieldTree<string>>> = {
      title: draftForm.title,
      start: draftForm.start,
      end: draftForm.end,
      amount: draftForm.amount,
      currency: draftForm.currency,
    };

    const errors: ValidationError.WithOptionalFieldTree[] = [];
    let hasOtherErrors = false;
    for (const [name, messages] of Object.entries(problemFieldErrors(error))) {
      const fieldTree = fields[name];
      if (fieldTree) {
        errors.push(...messages.map((message) => ({ kind: 'server', fieldTree, message })));
      } else {
        hasOtherErrors = true;
      }
    }

    if (errors.length === 0 || hasOtherErrors) {
      this.createError.set(errorMessage(error));
    }

    return errors;
  }

  protected selectRoom(roomId: number): void {
    this.updateQuery({ roomId });
  }

  protected selectDate(date: string): void {
    this.updateQuery({ date });
  }

  private updateQuery(queryParams: Record<string, string | number>): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }
}
