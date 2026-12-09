import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';

import { Booking, BookingStatus } from '../../../../core/models/booking';
import { utcDayOf } from '../../../../core/utils/utc-date';

const statusBadges: Record<BookingStatus, { label: string; style: string }> = {
  PendingPayment: { label: 'Pending payment', style: 'text-bg-warning' },
  Confirmed: { label: 'Confirmed', style: 'text-bg-success' },
  Cancelled: { label: 'Cancelled', style: 'text-bg-secondary' },
  PaymentFailed: { label: 'Payment failed', style: 'text-bg-secondary' },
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
  readonly cancellingId = input<number>();

  readonly cancelBooking = output<Booking>();

  protected readonly statusBadges = statusBadges;
  protected readonly localTimeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;

  protected utcFormat(utcTimestamp: string): string {
    return utcDayOf(utcTimestamp) === this.date() ? 'HH:mm' : 'MMM d, HH:mm';
  }
}
