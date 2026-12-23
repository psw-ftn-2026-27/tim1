import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../auth';

type ConfirmationState = 'ready' | 'pending' | 'confirmed' | 'already-confirmed' | 'invalid' | 'resent';

// Stranica na koju vodi link iz mejla. Adresa se potvrđuje tek klikom na dugme, a ne pri
// otvaranju stranice, jer neki programi za poštu sami otvaraju linkove da bi ih proverili.
@Component({
  imports: [RouterLink],
  selector: 'app-confirm-email',
  styleUrl: './confirm-email.scss',
  templateUrl: './confirm-email.html',
})
export class ConfirmEmail {
  protected readonly auth = inject(Auth);

  // Vrednosti iz adrese linka (?userId=…&token=…)
  readonly userId = input('');
  readonly token = input('');

  protected readonly state = signal<ConfirmationState>('ready');
  protected readonly resendFailed = signal(false);

  protected async confirm(): Promise<void> {
    this.state.set('pending');
    try {
      const result = await this.auth.confirmEmail(this.userId(), this.token());
      this.state.set(result.wasAlreadyConfirmed ? 'already-confirmed' : 'confirmed');
      // Prijavljen korisnik odmah dobija token sa potvrđenom adresom, pa baner nestaje
      if (this.auth.isLoggedIn()) {
        await this.auth.refreshToken();
      }
    } catch {
      this.state.set('invalid');
    }
  }

  protected async resend(): Promise<void> {
    this.resendFailed.set(false);
    try {
      await this.auth.resendConfirmation();
      this.state.set('resent');
    } catch {
      this.resendFailed.set(true);
    }
  }
}
