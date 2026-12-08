import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';

import { Booking } from '../../../../core/models/booking';
import { utcDayOf } from '../../../../core/utils/utc-date';

@Component({
  selector: 'app-booking-table',
  imports: [DatePipe],
  templateUrl: './booking-table.html',
})
export class BookingTable {
  readonly bookings = input.required<Booking[]>();
  readonly date = input.required<string>();

  protected readonly localTimeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;

  protected utcFormat(utcTimestamp: string): string {
    return utcDayOf(utcTimestamp) === this.date() ? 'HH:mm' : 'MMM d, HH:mm';
  }
}
