import { Routes } from '@angular/router';

import { authGuard, guestGuard, loginRoute } from './core/auth/auth-guard';
import { Login } from './features/login/login';
import { Schedule } from './features/schedule/schedule';

export const routes: Routes = [
  { path: loginRoute, component: Login, canActivate: [guestGuard] },
  { path: '', component: Schedule, canActivate: [authGuard] },
  { path: '**', redirectTo: '' },
];
