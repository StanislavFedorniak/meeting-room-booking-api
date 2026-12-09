import { User } from './user';

export interface Credentials {
  email: string;
  password: string;
}

export interface LoginResult {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  user: User;
}
