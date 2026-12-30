import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Analytics } from '../../../../core/analytics/analytics';
import { PageResult } from '../../../../shared/api/page-result';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { formatAmount } from '../../../../shared/util/format-amount';
import { serverMessage } from '../../../../shared/util/server-message';
import { ProductDto, ProductSortOrder } from '../../api/payment-api-types';
import { ProductCatalog } from '../product-catalog';

@Component({
  imports: [FormField, RouterLink, RouterLinkActive, UserLink],
  selector: 'app-products',
  styleUrl: './products.scss',
  templateUrl: './products.html',
})
export class Products {
  private readonly productCatalog = inject(ProductCatalog);
  private readonly analytics = inject(Analytics);

  protected readonly pageSize = 12;
  protected readonly page = signal(1);

  // Prekidač i izbor sortiranja adresiraju resurs: promena vrednosti je nov zahtev serveru,
  // jer se filtriranje i sortiranje rade u bazi, a ne nad učitanom stranicom
  protected readonly filters = form(
    signal<{ onlyDiscounted: boolean; sort: ProductSortOrder }>({
      onlyDiscounted: false,
      sort: 'Name',
    }),
  );

  protected readonly productPage = httpResource<PageResult<ProductDto>>(() => {
    const params = new URLSearchParams();
    params.append('onlyDiscounted', String(this.filters.onlyDiscounted().value()));
    params.append('sort', this.filters.sort().value());
    params.append('page', String(this.page()));
    params.append('pageSize', String(this.pageSize));
    return `/api/payment/products?${params}`;
  });

  protected readonly itemCount = httpResource<number>(() => '/api/payment/cart/item-count');

  protected readonly formatAmount = formatAmount;

  protected pageCount(totalCount: number): number {
    return Math.max(1, Math.ceil(totalCount / this.pageSize));
  }

  // Svaka promena izbora vraća kupca na prvu stranicu, jer stara stranica u novom izboru
  // ne mora ni da postoji
  protected startOver(): void {
    this.page.set(1);
  }

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly added = signal<string | null>(null);

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { timeZone: 'UTC' });
  }

  // Koliko dana akcija još važi, po UTC danu kao ostatak modula: 0 je poslednji dan
  protected daysLeft(iso: string): number {
    const day = 24 * 60 * 60 * 1000;
    const endsOn = Date.parse(`${iso.slice(0, 10)}T00:00:00Z`);
    const today = Date.parse(`${new Date().toISOString().slice(0, 10)}T00:00:00Z`);
    return Math.round((endsOn - today) / day);
  }

  protected async addToCart(product: ProductDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.added.set(null);
    try {
      await this.productCatalog.addToCart({ type: product.type, entityId: product.entityId });
      this.analytics.track('add_to_cart', {
        product_type: product.type,
        product_id: product.entityId,
        price: product.price,
      });
      this.added.set(`${product.name} is in your cart.`);
      this.productPage.reload();
      this.itemCount.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not add the product to your cart.'));
    } finally {
      this.pending.set(false);
    }
  }

  // Srce na kartici: prazno dodaje turu na listu želja, popunjeno je uklanja.
  // Posle komande, uspele ili ne, katalog ponovo učitava proizvode, pa srce prikazuje ono što je server potvrdio.
  protected async toggleWishlist(product: ProductDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.added.set(null);
    const reference = { type: product.type, entityId: product.entityId };
    try {
      if (product.inWishlist) {
        await this.productCatalog.removeFromWishlist(reference);
      } else {
        await this.productCatalog.addToWishlist(reference);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not change your wishlist.'));
    } finally {
      this.productPage.reload();
      this.pending.set(false);
    }
  }
}
