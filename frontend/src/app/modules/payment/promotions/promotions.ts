import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChangePromotionDto, StartPromotionDto } from '../api/payment-api-types';

@Injectable({ providedIn: 'root' })
export class Promotions {
  private readonly http = inject(HttpClient);

  async startPromotion(dto: StartPromotionDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/promotions', dto));
  }

  async changePromotion(promotionId: string, dto: ChangePromotionDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`/api/payment/promotions/${promotionId}`, dto),
    );
  }

  async stopPromotion(promotionId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`/api/payment/promotions/${promotionId}/stop`, {}),
    );
  }
}
