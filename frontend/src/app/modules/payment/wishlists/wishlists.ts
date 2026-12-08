import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ProductReferenceDto } from '../api/payment-api-types';

@Injectable({ providedIn: 'root' })
export class Wishlists {
  private readonly http = inject(HttpClient);

  async removeItem(dto: ProductReferenceDto): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`/api/payment/wishlist/items/${dto.type}/${dto.entityId}`),
    );
  }

  async addToCart(dto: ProductReferenceDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/cart/items', dto));
  }
}
