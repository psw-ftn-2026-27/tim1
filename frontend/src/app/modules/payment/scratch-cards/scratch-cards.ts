import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApplyCouponDto, ProductReferenceDto } from '../api/payment-api-types';

@Injectable({ providedIn: 'root' })
export class ScratchCards {
  private readonly http = inject(HttpClient);

  async scratchToday(): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/scratch-cards/today', {}));
  }

  async addToCart(dto: ProductReferenceDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/cart/items', dto));
  }

  async applyCoupon(dto: ApplyCouponDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/payment/cart/coupon', dto));
  }
}
