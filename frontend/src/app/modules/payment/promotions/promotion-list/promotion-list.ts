import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PromotionDto } from '../../api/payment-api-types';
import { Promotions } from '../promotions';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-promotion-list',
  styleUrl: './promotion-list.scss',
  templateUrl: './promotion-list.html',
})
export class PromotionList {
  private readonly promotions = inject(Promotions);

  protected readonly pageSize = 10;
  protected readonly page = signal(1);

  protected readonly promotionPage = httpResource<PageResult<PromotionDto>>(
    () => `/api/payment/promotions?page=${this.page()}&pageSize=${this.pageSize}`,
  );

  // Akcija čije dugme „Stop" čeka drugi klik; projekat ne poznaje modalni dijalog
  protected readonly confirmingId = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected pageCount(totalCount: number): number {
    return Math.max(1, Math.ceil(totalCount / this.pageSize));
  }

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { timeZone: 'UTC' });
  }

  // Prvi klik traži potvrdu, drugi prekida akciju; posle komande lista se ponovo čita
  protected async stop(promotion: PromotionDto): Promise<void> {
    this.error.set(null);
    if (this.confirmingId() !== promotion.id) {
      this.confirmingId.set(promotion.id);
      return;
    }

    this.pending.set(true);
    try {
      await this.promotions.stopPromotion(promotion.id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not stop the promotion.'));
    } finally {
      this.confirmingId.set(null);
      this.promotionPage.reload();
      this.pending.set(false);
    }
  }
}
