import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Credentials, LoginResult } from '../models/auth';
import { API_BASE_URL } from '../tokens/api-base-url';

export const loginPath = '/api/auth/login';

@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  login(credentials: Credentials): Observable<LoginResult> {
    return this.http.post<LoginResult>(`${this.baseUrl}${loginPath}`, credentials);
  }
}
