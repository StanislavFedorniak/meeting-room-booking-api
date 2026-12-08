import { Routes } from '@angular/router';

import { Schedule } from './features/schedule/schedule';

export const routes: Routes = [
  { path: '', component: Schedule },
  { path: '**', redirectTo: '' },
];
