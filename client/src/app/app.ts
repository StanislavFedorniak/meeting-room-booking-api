import { Component, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';

import { AuthStore } from './core/auth/auth-store';
import { loginRoute } from './core/auth/auth-guard';

@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  templateUrl: './app.html',
})
export class App {
  private readonly router = inject(Router);
  private readonly authStore = inject(AuthStore);

  protected readonly user = this.authStore.user;

  protected logout(): void {
    this.authStore.clear();
    void this.router.navigate([`/${loginRoute}`]);
  }
}
