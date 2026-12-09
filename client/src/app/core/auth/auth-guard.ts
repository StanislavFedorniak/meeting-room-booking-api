import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';

import { AuthStore } from './auth-store';

export const loginRoute = 'login';

export const authGuard: CanActivateFn = (_route, state) => {
  const router = inject(Router);
  return inject(AuthStore).hasValidSession() ? true : loginUrlTree(router, state.url);
};

export const guestGuard: CanActivateFn = () =>
  inject(AuthStore).hasValidSession() ? inject(Router).parseUrl('/') : true;

export function loginUrlTree(router: Router, returnUrl: string): UrlTree {
  const isLoginUrl = returnUrl === '/' || returnUrl.startsWith(`/${loginRoute}`);
  return router.createUrlTree([`/${loginRoute}`], {
    queryParams: isLoginUrl ? {} : { returnUrl },
  });
}
