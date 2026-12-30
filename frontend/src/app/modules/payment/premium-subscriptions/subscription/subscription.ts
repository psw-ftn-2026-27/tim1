import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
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
  protected readonly notEnoughMoney = signal(false);
  protected readonly monthPaid = signal(false);

  // Neaktivno i dok se status ponovo učitava, da drugi klik ne pošalje istu komandu
  protected readonly commandsDisabled = computed(
    () => this.pending() || this.subscription.isLoading(),
  );

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { dateStyle: 'medium' });
  }

  protected async startTrial(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.premiumSubscriptions.startTrial();
    } catch (failure) {
      // Server vraća 400 samo kada je probni period već iskorišćen ili je mesec već plaćen
      const notAllowed = failure instanceof HttpErrorResponse && failure.status === 400;
      this.error.set(
        notAllowed
          ? 'Više nemate pravo na probni period.'
          : 'Probni period nije započet. Pokušajte ponovo.',
      );
    } finally {
      // I posle greške, da dugme nestane ako je probni period započet u drugom tabu
      this.subscription.reload();
      this.pending.set(false);
    }
  }

  protected async payMonth(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.premiumSubscriptions.payMonth();
      this.monthPaid.set(true);
    } catch (failure) {
      // Server vraća 400 samo kada u novčaniku nema dovoljno novca
      if (failure instanceof HttpErrorResponse && failure.status === 400) {
        this.notEnoughMoney.set(true);
      } else {
        // Odgovor može da se izgubi i posle uspele uplate, pa se pre novog pokušaja proverava datum
        this.error.set(
          'Uplata nije potvrđena. Proverite datum isteka i stanje pre nego što pokušate ponovo.',
        );
      }
    } finally {
      this.subscription.reload();
      this.pending.set(false);
    }
  }

  private clearMessages(): void {
    this.error.set(null);
    this.notEnoughMoney.set(false);
    this.monthPaid.set(false);
  }
}
