import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Room } from '../models/room';
import { API_BASE_URL } from '../tokens/api-base-url';

@Service()
export class RoomsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(`${this.baseUrl}/api/rooms`);
  }
}
