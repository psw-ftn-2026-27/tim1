import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Analytics } from '../../../../core/analytics/analytics';
import { formatAmount } from '../../../../shared/util/format-amount';
import { serverMessage } from '../../../../shared/util/server-message';
import { WishlistItemDto } from '../../api/payment-api-types';
import { Wishlists } from '../wishlists';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-wishlist',
  styleUrl: './wishlist.scss',
  templateUrl: './wishlist.html',
})
export class Wishlist {
  private readonly wishlists = inject(Wishlists);
  private readonly analytics = inject(Analytics);

  // Server vraća samo ture koje su sada na listi, od najnovije dodate.
  protected readonly items = httpResource<WishlistItemDto[]>(() => '/api/payment/wishlist');

  protected readonly formatAmount = formatAmount;

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Procenat sniženja od dodavanja na listu, zaokružen na ceo broj (pravilo P7).
  // Postoji samo kad je tura pojeftinila; inače null.
  protected discountPercent(item: WishlistItemDto): number | null {
    if (item.currentPrice >= item.priceAtAddition) {
      return null;
    }
    return Math.round(((item.priceAtAddition - item.currentPrice) / item.priceAtAddition) * 100);
  }

  // Popunjeno srce uklanja turu sa liste; posle komande, uspele ili ne, lista se ponovo učitava.
  protected async removeItem(item: WishlistItemDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.wishlists.removeItem({ type: item.type, entityId: item.entityId });
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not remove the tour from your wishlist.'));
    } finally {
      this.items.reload();
      this.pending.set(false);
    }
  }

  // Tura ostaje na listi i dobija oznaku „In cart“; sa liste nestaje tek kad se korpa plati.
  protected async addToCart(item: WishlistItemDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.wishlists.addToCart({ type: item.type, entityId: item.entityId });
      this.analytics.track('add_to_cart', {
        product_type: item.type,
        product_id: item.entityId,
        price: item.currentPrice,
      });
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not add the tour to your cart.'));
    } finally {
      this.items.reload();
      this.pending.set(false);
    }
  }
}
