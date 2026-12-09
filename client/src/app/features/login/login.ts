import { Component, computed, inject, input, signal } from '@angular/core';
import { FieldTree, FormField, email, form, required, submit } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { AuthStore } from '../../core/auth/auth-store';
import { Credentials } from '../../core/models/auth';
import { AuthService } from '../../core/services/auth-service';
import { errorMessage } from '../../core/utils/error-message';

@Component({
  selector: 'app-login',
  imports: [FormField],
  templateUrl: './login.html',
})
export class Login {
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly authStore = inject(AuthStore);

  readonly returnUrl = input<string>();

  private readonly credentials = signal<Credentials>({ email: '', password: '' });
  protected readonly loginForm = form(this.credentials, (credentials) => {
    required(credentials.email, { message: 'Email is required.' });
    email(credentials.email, { message: 'Enter a valid email address.' });
    required(credentials.password, { message: 'Password is required.' });
  });

  protected readonly error = signal<string | undefined>(undefined);
  protected readonly submitDisabled = computed(
    () => this.loginForm().invalid() || this.loginForm().submitting(),
  );

  protected showErrors(field: FieldTree<string>): boolean {
    const state = field();
    return state.touched() && state.invalid();
  }

  protected async login(event: Event): Promise<void> {
    event.preventDefault();
    this.error.set(undefined);

    await submit(this.loginForm, async (loginForm) => {
      try {
        const result = await firstValueFrom(this.authService.login(loginForm().value()));
        this.authStore.start(result);
        await this.router.navigateByUrl(this.safeReturnUrl());
      } catch (error: unknown) {
        this.error.set(errorMessage(error));
        loginForm.password().value.set('');
        loginForm.password().focusBoundControl();
      }
      return undefined;
    });
  }

  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url?.startsWith('/') && !url.startsWith('//') ? url : '/';
  }
}
