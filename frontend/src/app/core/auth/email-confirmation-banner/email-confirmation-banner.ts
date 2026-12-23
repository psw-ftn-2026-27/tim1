import { Component, inject, signal } from '@angular/core';
import { Auth } from '../auth';

type ResendState = 'idle' | 'pending' | 'sent' | 'failed';

// Traka na vrhu svake stranice dok prijavljeni korisnik ne potvrdi adresu
@Component({
  selector: 'app-email-confirmation-banner',
  styleUrl: './email-confirmation-banner.scss',
  templateUrl: './email-confirmation-banner.html',
})
export class EmailConfirmationBanner {
  protected readonly auth = inject(Auth);

  protected readonly resendState = signal<ResendState>('idle');

  protected async resend(): Promise<void> {
    this.resendState.set('pending');
    try {
      await this.auth.resendConfirmation();
      this.resendState.set('sent');
    } catch {
      this.resendState.set('failed');
    }
  }
}
