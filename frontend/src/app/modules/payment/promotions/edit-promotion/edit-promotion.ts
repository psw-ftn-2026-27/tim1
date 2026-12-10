import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { PromotionDto, StartPromotionDto } from '../../api/payment-api-types';
import { PromotionForm, createPromotionForm } from '../promotion-form/promotion-form';
import { Promotions } from '../promotions';

@Component({
  imports: [PromotionForm, RouterLink],
  selector: 'app-edit-promotion',
  styleUrl: './edit-promotion.scss',
  templateUrl: './edit-promotion.html',
})
export class EditPromotion {
  private readonly promotions = inject(Promotions);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  // Stranica sama čita svoju akciju, jer stanje ne preživi navigaciju; server skriva tuđu
  // akciju, pa je odgovor tada „ne postoji"
  protected readonly promotion = httpResource<PromotionDto>(
    () => `/api/payment/promotions/${this.id()}`,
  );

  // Forma počinje od pročitane akcije
  protected readonly fields = createPromotionForm(() =>
    this.promotion.hasValue() ? this.promotion.value() : null,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async change(dto: StartPromotionDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.promotions.changePromotion(this.id(), {
        percent: dto.percent,
        startsAt: dto.startsAt,
        endsAt: dto.endsAt,
      });
      await this.router.navigate(['/payment/promotions']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The promotion was not changed.'));
    } finally {
      this.pending.set(false);
    }
  }
}
