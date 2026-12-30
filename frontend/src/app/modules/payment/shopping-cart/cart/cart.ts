import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Analytics } from '../../../../core/analytics/analytics';
import { formatAmount } from '../../../../shared/util/format-amount';
import { serverMessage } from '../../../../shared/util/server-message';
import { CartDto, CartItemDto, PriceDto, UsableGiftCardDto } from '../../api/payment-api-types';
import { ShoppingCart } from '../shopping-cart';

@Component({
  imports: [FormField, RouterLink, RouterLinkActive],
  selector: 'app-cart',
  styleUrl: './cart.scss',
  templateUrl: './cart.html',
})
export class Cart {
  private readonly shoppingCart = inject(ShoppingCart);
  private readonly analytics = inject(Analytics);

  protected readonly cart = httpResource<CartDto>(() => '/api/payment/cart');

  protected readonly hasItems = computed(() => (this.cart.value()?.items.length ?? 0) > 0);

  // The typed code and the chosen card; an empty value means none.
  protected readonly discounts = form(signal({ couponCode: '', giftCardId: '' }));

  // The coupon the cart remembers; a typed code counts only after "Apply coupon".
  protected readonly appliedCode = computed(() => this.cart.value()?.couponCode ?? '');
  protected readonly couponError = signal<string | null>(null);

  protected readonly usableGiftCards = httpResource<UsableGiftCardDto[]>(() =>
    this.hasItems() ? '/api/payment/cart/usable-gift-cards' : undefined,
  );

  // The server calculates the price again whenever the applied code or the chosen card changes.
  protected readonly price = httpResource<PriceDto>(() => {
    if (!this.hasItems()) {
      return undefined;
    }
    const params = new URLSearchParams();
    if (this.appliedCode() !== '') {
      params.set('couponCode', this.appliedCode());
    }
    const giftCardId = this.discounts.giftCardId().value();
    if (giftCardId !== '') {
      params.set('giftCardId', giftCardId);
    }
    return `/api/payment/cart/price?${params.toString()}`;
  });

  // The price, or nothing while there is none. Reading value() of a failed request throws, so
  // everything outside the summary, which checks hasValue() itself, reads the price from here.
  protected readonly shownPrice = computed(() =>
    this.price.hasValue() ? this.price.value() : undefined,
  );

  protected readonly priceError = computed(() =>
    serverMessage(this.price.error(), 'Could not calculate the price. Try again later.'),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly bought = signal<string | null>(null);
  protected readonly buyError = signal<string | null>(null);

  protected readonly formatAmount = formatAmount;

  // Cena kojom korpa računa stavku: akcijska dok akcija važi, inače redovna.
  // Server je čita u momentu čitanja korpe, pa korpa ništa ne pamti.
  protected cartPrice(item: CartItemDto): number {
    return item.promotionalPrice ?? item.price;
  }

  // Popust kupona u procentima za stavku na koju se kupon odnosi, računat od cene kojom
  // korpa računa. Server vraća naziv proizvoda i iznos popusta, pa se stavka prepoznaje
  // po nazivu; za ostale stavke null.
  protected couponPercent(item: CartItemDto): number | null {
    const price = this.shownPrice();
    const itemPrice = this.cartPrice(item);
    if (!price?.couponProductName || price.couponProductName !== item.name || itemPrice === 0) {
      return null;
    }
    return Math.round((price.couponDiscount / itemPrice) * 100);
  }

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { timeZone: 'UTC' });
  }

  protected async applyCoupon(): Promise<void> {
    const code = this.discounts.couponCode().value().trim();
    if (code === '') {
      return;
    }
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.shoppingCart.applyCoupon({ code });
      this.discounts.couponCode().value.set('');
      this.cart.reload();
    } catch (failure) {
      this.couponError.set(serverMessage(failure, 'Could not apply the coupon.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeCoupon(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.shoppingCart.removeCoupon();
    } catch (failure) {
      this.couponError.set(serverMessage(failure, 'Could not remove the coupon.'));
    } finally {
      this.cart.reload();
      this.pending.set(false);
    }
  }

  protected async buyProducts(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    // The cart is emptied by the purchase, so what the event needs is remembered first.
    const items = this.cart.value()?.items ?? [];
    const paid = this.shownPrice()?.finalPrice ?? this.cart.value()?.total ?? 0;
    try {
      await this.shoppingCart.checkout(
        this.appliedCode() || undefined,
        this.discounts.giftCardId().value() || undefined,
      );
      this.analytics.track('purchase', {
        product_types: [...new Set(items.map((item) => item.type))].join(','),
        item_count: items.length,
        value: paid,
        // Prices are in EC, the platform's own coin; GA4 accepts only real currency codes,
        // so 1 EC is reported as 1 EUR.
        currency: 'EUR',
      });
      this.bought.set('Your products are paid for from your wallet.');
      this.discounts().reset({ couponCode: '', giftCardId: '' });
      this.cart.reload();
      this.usableGiftCards.reload();
    } catch (failure) {
      this.buyError.set(serverMessage(failure, 'Could not buy the products in your cart.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeItem(item: CartItemDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.shoppingCart.removeItem({ type: item.type, entityId: item.entityId });
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not remove the item from your cart.'));
    } finally {
      this.cart.reload();
      this.price.reload();
      this.pending.set(false);
    }
  }

  private clearMessages(): void {
    this.error.set(null);
    this.bought.set(null);
    this.buyError.set(null);
    this.couponError.set(null);
  }
}
