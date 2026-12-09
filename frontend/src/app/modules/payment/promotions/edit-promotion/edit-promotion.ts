import { httpResource } from '@angular/common/http';
import { Component, inject, input, linkedSignal, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { PromotionDto } from '../../api/payment-api-types';
import { Promotions } from '../promotions';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-edit-promotion',
  styleUrl: './edit-promotion.scss',
  templateUrl: './edit-promotion.html',
})
export class EditPromotion {
  private readonly promotions = inject(Promotions);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  // Forma sama čita svoju akciju, jer stanje stranice ne preživi navigaciju; server
  // skriva tuđu akciju, pa je odgovor tada „ne postoji"
  protected readonly promotion = httpResource<PromotionDto>(
    () => `/api/payment/promotions/${this.id()}`,
  );

  protected readonly today = new Date().toISOString().slice(0, 10);

  // Forma počinje od pročitane akcije: model se preračuna kada odgovor stigne
  private readonly model = linkedSignal(() => {
    const loaded = this.promotion.hasValue() ? this.promotion.value() : null;
    return {
      percent: loaded?.percent ?? 10,
      // Datum iz ISO zapisa; period se čita i zadaje u UTC
      startsOn: loaded ? loaded.startsAt.slice(0, 10) : '',
      endsOn: loaded ? loaded.endsAt.slice(0, 10) : '',
    };
  });

  protected readonly form = form(this.model, (path) => {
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
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.promotions.changePromotion(this.id(), {
        percent: this.form.percent().value(),
        startsAt: new Date(`${this.form.startsOn().value()}T00:00:00Z`).toISOString(),
        endsAt: new Date(`${this.form.endsOn().value()}T23:59:59Z`).toISOString(),
      });
      await this.router.navigate(['/payment/promotions']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The promotion was not changed.'));
    } finally {
      this.pending.set(false);
    }
  }
}
