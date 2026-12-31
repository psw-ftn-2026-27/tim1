import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { RewardOfferDto } from '../../api/payment-api-types';
import { ScratchRewards } from '../scratch-rewards';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-reward',
  styleUrl: './create-reward.scss',
  templateUrl: './create-reward.html',
})
export class CreateReward {
  private readonly scratchRewards = inject(ScratchRewards);
  private readonly router = inject(Router);

  protected readonly offer = httpResource<RewardOfferDto>(
    () => '/api/payment/scratch-rewards/offer',
  );

  protected readonly form = form(
    signal({
      productId: '',
      percent: 10,
      quantity: 10,
    }),
    (path) => {
      required(path.productId, { message: 'Choose a tour.' });
      required(path.percent, { message: 'The discount percent is required.' });
      min(path.percent, 1, { message: 'The discount percent must be between 1 and 100.' });
      max(path.percent, 100, { message: 'The discount percent must be between 1 and 100.' });
      validate(path.percent, ({ value }) =>
        Number.isInteger(value())
          ? null
          : { kind: 'integer', message: 'The discount percent must be a whole number.' },
      );
      required(path.quantity, { message: 'The number of pieces is required.' });
      min(path.quantity, 1, { message: 'The number of pieces must be between 1 and 100.' });
      max(path.quantity, 100, { message: 'The number of pieces must be between 1 and 100.' });
      validate(path.quantity, ({ value }) =>
        Number.isInteger(value())
          ? null
          : { kind: 'integer', message: 'The number of pieces must be a whole number.' },
      );
    },
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Datum određuje server; ovde se samo prikazuje, npr. „Monday, 4 January"
  protected formatDate(isoDate: string): string {
    const date = new Date(isoDate);
    const weekday = date.toLocaleDateString('en-GB', { weekday: 'long', timeZone: 'UTC' });
    const day = date.toLocaleDateString('en-GB', { day: 'numeric', month: 'long', timeZone: 'UTC' });
    return `${weekday}, ${day}`;
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending() || !this.form().valid()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await this.scratchRewards.offerReward(this.form().value());
      await this.router.navigate(['/payment/scratch-rewards']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The reward was not created.'));
    } finally {
      this.pending.set(false);
    }
  }
}
