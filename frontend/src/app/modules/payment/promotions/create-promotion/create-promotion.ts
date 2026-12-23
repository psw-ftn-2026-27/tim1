import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { OwnedProductDto, StartPromotionDto } from '../../api/payment-api-types';
import { PromotionForm, createPromotionForm } from '../promotion-form/promotion-form';
import { Promotions } from '../promotions';

@Component({
  imports: [PromotionForm, RouterLink],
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

  protected readonly fields = createPromotionForm();
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async create(dto: StartPromotionDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.promotions.startPromotion(dto);
      await this.router.navigate(['/payment/promotions']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The promotion was not started.'));
    } finally {
      this.pending.set(false);
    }
  }
}
