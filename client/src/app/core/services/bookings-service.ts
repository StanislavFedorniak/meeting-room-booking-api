import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Booking, CreateBooking } from '../models/booking';
import { API_BASE_URL } from '../tokens/api-base-url';

@Service()
export class BookingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getRoomSchedule(roomId: number, date: string): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.baseUrl}/api/rooms/${roomId}/bookings`, {
      params: { date },
    });
  }

  createBooking(booking: CreateBooking): Observable<Booking> {
    return this.http.post<Booking>(`${this.baseUrl}/api/bookings`, booking);
  }

  cancelBooking(id: number): Observable<Booking> {
    return this.http.post<Booking>(`${this.baseUrl}/api/bookings/${id}/cancel`, null);
  }
}
