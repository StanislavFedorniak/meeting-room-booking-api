import { Component, input, output } from '@angular/core';

import { Room } from '../../../../core/models/room';

@Component({
  selector: 'app-schedule-filters',
  templateUrl: './schedule-filters.html',
})
export class ScheduleFilters {
  readonly rooms = input.required<Room[]>();
  readonly roomId = input<number>();
  readonly date = input.required<string>();

  readonly roomChange = output<number>();
  readonly dateChange = output<string>();

  protected selectRoom(value: string): void {
    this.roomChange.emit(Number(value));
  }

  protected selectDate(value: string): void {
    if (value) {
      this.dateChange.emit(value);
    }
  }
}
