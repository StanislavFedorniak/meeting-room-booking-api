import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';

import { BookingsService } from '../../core/services/bookings-service';
import { RoomsService } from '../../core/services/rooms-service';
import { errorMessage } from '../../core/utils/error-message';
import { isIsoDate, todayUtc } from '../../core/utils/utc-date';
import { BookingTable } from './components/booking-table/booking-table';
import { ScheduleFilters } from './components/schedule-filters/schedule-filters';

@Component({
  selector: 'app-schedule',
  imports: [BookingTable, ScheduleFilters],
  templateUrl: './schedule.html',
})
export class Schedule {
  private readonly router = inject(Router);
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
