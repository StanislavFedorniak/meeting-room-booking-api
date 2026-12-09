import { Service, computed, signal } from '@angular/core';

import { LoginResult } from '../models/auth';
import { User } from '../models/user';

interface Session {
  accessToken: string;
  expiresAtUtc: string;
  user: User;
}

const storageKey = 'meeting-room-booking.session';

@Service()
export class AuthStore {
  private readonly session = signal<Session | undefined>(readStoredSession());

  readonly user = computed(() => this.session()?.user);

  accessToken(): string | undefined {
    return this.hasValidSession() ? this.session()?.accessToken : undefined;
  }

  hasValidSession(): boolean {
    const session = this.session();
    return !!session && Date.parse(session.expiresAtUtc) > Date.now();
  }

  start(result: LoginResult): void {
    const session: Session = {
      accessToken: result.accessToken,
      expiresAtUtc: result.expiresAtUtc,
      user: result.user,
    };
    sessionStorage.setItem(storageKey, JSON.stringify(session));
    this.session.set(session);
  }

  clear(): void {
    sessionStorage.removeItem(storageKey);
    this.session.set(undefined);
  }
}

function readStoredSession(): Session | undefined {
  const stored = sessionStorage.getItem(storageKey);
  if (!stored) {
    return undefined;
  }

  try {
    const session = JSON.parse(stored) as Partial<Session> | null;
    return session?.accessToken && session.expiresAtUtc && session.user
      ? (session as Session)
      : undefined;
  } catch {
    return undefined;
  }
}
