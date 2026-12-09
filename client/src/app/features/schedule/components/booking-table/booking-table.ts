import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';

import { Booking, BookingStatus, PaymentOutcome } from '../../../../core/models/booking';
import { utcDayOf, utcTimeOf } from '../../../../core/utils/utc-date';

export interface BookingAction {
  bookingId: number;
  action: 'cancel' | PaymentOutcome;
}

const statusBadges: Record<BookingStatus, { label: string; style: string }> = {
  PendingPayment: { label: 'Pending payment', style: 'text-bg-warning' },
  Confirmed: { label: 'Confirmed', style: 'text-bg-success' },
  Cancelled: { label: 'Cancelled', style: 'text-bg-secondary' },
  PaymentFailed: { label: 'Payment failed', style: 'text-bg-danger' },
  Expired: { label: 'Expired', style: 'text-bg-secondary' },
};

@Component({
  selector: 'app-booking-table',
  imports: [DatePipe],
  templateUrl: './booking-table.html',
})
export class BookingTable {
  readonly bookings = input.required<Booking[]>();
  readonly date = input.required<string>();
  readonly busy = input<BookingAction>();

  readonly cancelBooking = output<Booking>();
  readonly simulatePayment = output<{ booking: Booking; outcome: PaymentOutcome }>();

  protected readonly statusBadges = statusBadges;
  protected readonly localTimeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;

  protected isBusy(booking: Booking, action: BookingAction['action']): boolean {
    const busy = this.busy();
    return busy?.bookingId === booking.id && busy.action === action;
  }

  protected awaitsMyPayment(booking: Booking): boolean {
    return booking.isMine && booking.status === 'PendingPayment';
  }

  protected utcTime(utcTimestamp: string): string {
    return utcTimeOf(utcTimestamp);
  }

  protected utcFormat(utcTimestamp: string): string {
    return utcDayOf(utcTimestamp) === this.date() ? 'HH:mm' : 'MMM d, HH:mm';
  }
}
