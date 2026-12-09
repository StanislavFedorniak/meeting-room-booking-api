import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { loginPath } from '../services/auth-service';
import { API_BASE_URL } from '../tokens/api-base-url';
import { AuthStore } from './auth-store';
import { loginUrlTree } from './auth-guard';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const baseUrl = inject(API_BASE_URL);
  if (!request.url.startsWith(`${baseUrl}/`)) {
    return next(request);
  }

  const store = inject(AuthStore);
  const router = inject(Router);
  const token = store.accessToken();
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        request.url !== `${baseUrl}${loginPath}`
      ) {
        store.clear();
        void router.navigateByUrl(loginUrlTree(router, router.url));
      }
      return throwError(() => error);
    }),
  );
};
