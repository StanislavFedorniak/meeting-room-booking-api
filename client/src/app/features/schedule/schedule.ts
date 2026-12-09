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
import { finalize, firstValueFrom } from 'rxjs';

import { Booking } from '../../core/models/booking';
import { BookingsService } from '../../core/services/bookings-service';
import { RoomsService } from '../../core/services/rooms-service';
import { errorMessage, problemFieldErrors } from '../../core/utils/error-message';
import {
  isIsoDate,
  overlapsUtcDay,
  todayUtc,
  utcDayOf,
  utcInputToIso,
} from '../../core/utils/utc-date';
import { BookingDraft, bookingDraftSchema, defaultBookingDraft } from './booking-draft';
import { BookingForm } from './components/booking-form/booking-form';
import { BookingTable } from './components/booking-table/booking-table';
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

  protected readonly selectedRoomName = computed(
    () => this.roomList().find((room) => room.id === this.selectedRoomId())?.name,
  );

  private readonly draft = linkedSignal<string, BookingDraft>({
    source: this.selectedDate,
    computation: (date, previous) => ({
      ...defaultBookingDraft(date),
      title: previous?.value.title ?? '',
    }),
  });
  protected readonly bookingForm = form(this.draft, bookingDraftSchema);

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

  protected readonly cancellingId = signal<number | undefined>(undefined);
  protected readonly cancelResult = linkedSignal<
    unknown,
    { isError: boolean; message: string } | undefined
  >({
    source: this.selection,
    computation: () => undefined,
  });
  private readonly cancelStatus = viewChild<ElementRef<HTMLElement>>('cancelStatus');

  protected cancelBooking(booking: Booking): void {
    this.cancellingId.set(booking.id);
    this.cancelResult.set(undefined);

    this.bookingsService
      .cancelBooking(booking.id)
      .pipe(finalize(() => this.cancellingId.set(undefined)))
      .subscribe({
        next: () => {
          this.bookings.update((bookings) => bookings?.filter((item) => item.id !== booking.id));
          this.showCancelResult(false, `Booking "${booking.title}" cancelled.`);
        },
        error: (error: unknown) =>
          this.showCancelResult(true, `Could not cancel the booking. ${errorMessage(error)}`),
      });
  }

  private showCancelResult(isError: boolean, message: string): void {
    this.cancelResult.set({ isError, message });
    afterNextRender(() => this.cancelStatus()?.nativeElement.focus(), {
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
      try {
        const booking = await firstValueFrom(
          this.bookingsService.createBooking({
            roomId,
            title: draft.title.trim(),
            start: utcInputToIso(draft.start),
            end: utcInputToIso(draft.end),
          }),
        );
        this.showCreated(booking);
        draftForm().reset(defaultBookingDraft(this.selectedDate()));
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

    if (isOnSelectedDay) {
      this.bookings.update((bookings) =>
        bookings
          ? [...bookings, booking].sort((a, b) => Date.parse(a.startUtc) - Date.parse(b.startUtc))
          : bookings,
      );
      this.createSuccess.set(`Booking "${booking.title}" created.`);
    } else {
      this.createSuccess.set(
        `Booking "${booking.title}" created for ${utcDayOf(booking.startUtc)} (UTC).`,
      );
    }
  }

  private submissionErrors(
    draftForm: FieldTree<BookingDraft>,
    error: unknown,
  ): ValidationError.WithOptionalFieldTree[] {
    const fields: Partial<Record<string, FieldTree<string>>> = {
      title: draftForm.title,
      start: draftForm.start,
      end: draftForm.end,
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
