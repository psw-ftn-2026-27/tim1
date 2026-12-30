import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const TOKEN_KEY = 'explorer.token';
const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

export interface User {
  id: string;
  // Korisničko ime, koje se prikazuje svuda; token izdat ranije može još da nosi adresu kao ime
  username: string;
  email: string;
  roles: string[];
  // Potvrđena email adresa; bez nje server odbija kupovinu, komentare i objavu bloga
  emailVerified: boolean;
}

interface TokenResponse {
  accessToken: string;
}

export interface EmailConfirmationResult {
  wasAlreadyConfirmed: boolean;
}

function decodeUser(token: string | null): User | null {
  if (token === null) {
    return null;
  }
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    const claim = payload[ROLE_CLAIM];
    let roles: string[] = [];
    if (typeof claim === 'string') {
      roles = [claim];
    } else if (Array.isArray(claim)) {
      roles = claim;
    }
    // Server upisuje oznaku kao tekst, a u tokenu ona stiže kao JSON vrednost true ili false
    const emailVerified = String(payload.email_verified) === 'true';
    // Token izdat pre uvođenja korisničkih imena nema polje name, pa se tada prikazuje adresa
    const username = payload.name ?? payload.email;
    return { id: payload.sub, username, email: payload.email, roles, emailVerified };
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly token = signal<string | null>(localStorage.getItem(TOKEN_KEY));

  readonly accessToken = computed(() => this.token());
  readonly user = computed(() => decodeUser(this.token()));
  readonly isLoggedIn = computed(() => this.user() !== null);

  // Prijava korisničkim imenom ili adresom; server ih razlikuje po znaku @
  async login(usernameOrEmail: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/login', { usernameOrEmail, password });
  }

  async register(username: string, email: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/register', { username, email, password });
  }

  // Potvrda adrese linkom iz mejla; radi i kada niko nije prijavljen u ovom browseru
  async confirmEmail(userId: string, token: string): Promise<EmailConfirmationResult> {
    return firstValueFrom(
      this.http.post<EmailConfirmationResult>('/api/identity/email-confirmation', { userId, token }),
    );
  }

  async resendConfirmation(): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/identity/email-confirmation/resend', null));
  }

  // Token nosi stanje naloga iz trenutka izdavanja, pa se posle potvrde adrese traži nov
  async forgotPassword(email: string): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/identity/password/forgot', { email }));
  }

  async resetPassword(userId: string, token: string, newPassword: string): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/identity/password/reset', { userId, token, newPassword }));
  }

  // Prva lozinka za nalog koji je administrator otvorio ugostitelju
  async acceptInvitation(userId: string, token: string, password: string): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/identity/invitation/accept', { userId, token, password }));
  }

  async refreshToken(): Promise<void> {
    const response = await firstValueFrom(this.http.post<TokenResponse>('/api/identity/token', null));
    this.store(response.accessToken);
  }

  logout(): void {
    this.token.set(null);
    localStorage.removeItem(TOKEN_KEY);
  }

  private async authenticate(url: string, body: object): Promise<void> {
    const response = await firstValueFrom(this.http.post<TokenResponse>(url, body));
    this.store(response.accessToken);
  }

  private store(accessToken: string): void {
    localStorage.setItem(TOKEN_KEY, accessToken);
    this.token.set(accessToken);
  }
}
