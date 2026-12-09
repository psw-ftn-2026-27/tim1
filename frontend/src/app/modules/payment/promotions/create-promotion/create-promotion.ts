import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { OwnedProductDto } from '../../api/payment-api-types';
import { Promotions } from '../promotions';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-promotion',
  styleUrl: './create-promotion.scss',
  templateUrl: './create-promotion.html',
})
export class CreatePromotion {
  private readonly promotions = inject(Promotions);
  private readonly router = inject(Router);

  protected readonly ownedProducts = httpResource<OwnedProductDto[]>(
    () => '/api/payment/promotions/owned-products',
  );

  // Dani se zadaju kao datumi; akcija traje od početka prvog do kraja poslednjeg dana, u UTC
  protected readonly today = new Date().toISOString().slice(0, 10);

  protected readonly form = form(
    signal({ productId: '', percent: 10, startsOn: '', endsOn: '' }),
    (path) => {
      required(path.productId, { message: 'Choose a product.' });
      required(path.percent, { message: 'The discount percent is required.' });
      min(path.percent, 1, { message: 'The discount percent must be between 1 and 100.' });
      max(path.percent, 100, { message: 'The discount percent must be between 1 and 100.' });
      required(path.startsOn, { message: 'The first day is required.' });
      required(path.endsOn, { message: 'The last day is required.' });
      validate(path.endsOn, ({ value, valueOf }) => {
        if (!value()) {
          return null;
        }
        if (valueOf(path.startsOn) && value() < valueOf(path.startsOn)) {
          return { kind: 'order', message: 'The last day cannot be before the first day.' };
        }
        return value() < this.today
          ? { kind: 'past', message: 'The last day cannot be in the past.' }
          : null;
      });
    },
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.promotions.startPromotion({
        productId: this.form.productId().value(),
        percent: this.form.percent().value(),
        startsAt: new Date(`${this.form.startsOn().value()}T00:00:00Z`).toISOString(),
        endsAt: new Date(`${this.form.endsOn().value()}T23:59:59Z`).toISOString(),
      });
      await this.router.navigate(['/payment/promotions']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The promotion was not started.'));
    } finally {
      this.pending.set(false);
    }
  }
}
