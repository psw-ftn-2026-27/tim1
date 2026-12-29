import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatAmount } from '../../../../shared/util/format-amount';
import { PremiumSubscriptionDto } from '../../api/payment-api-types';
import { PremiumSubscriptions } from '../premium-subscriptions';

@Component({
  imports: [RouterLink],
  selector: 'app-subscription',
  styleUrl: './subscription.scss',
  templateUrl: './subscription.html',
})
export class Subscription {
  private readonly premiumSubscriptions = inject(PremiumSubscriptions);

  protected readonly subscription = httpResource<PremiumSubscriptionDto>(
    () => '/api/payment/premium-subscription',
  );

  protected readonly formatAmount = formatAmount;

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { dateStyle: 'medium' });
  }

  protected async startTrial(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.premiumSubscriptions.startTrial();
    } catch (failure) {
      // Server vraća 400 samo kada je probni period već iskorišćen
      const alreadyUsed = failure instanceof HttpErrorResponse && failure.status === 400;
      this.error.set(
        alreadyUsed
          ? 'Probni period je već iskorišćen.'
          : 'Probni period nije započet. Pokušajte ponovo.',
      );
    } finally {
      // I posle greške, da dugme nestane ako je probni period započet u drugom tabu
      this.subscription.reload();
      this.pending.set(false);
    }
  }
}
