import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Analytics } from '../../../../core/analytics/analytics';
import { formatAmount } from '../../../../shared/util/format-amount';
import { serverMessage } from '../../../../shared/util/server-message';
import { ProductDto } from '../../api/payment-api-types';
import { ProductCatalog } from '../product-catalog';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-products',
  styleUrl: './products.scss',
  templateUrl: './products.html',
})
export class Products {
  private readonly productCatalog = inject(ProductCatalog);
  private readonly analytics = inject(Analytics);

  protected readonly products = httpResource<ProductDto[]>(() => '/api/payment/products');
  protected readonly itemCount = httpResource<number>(() => '/api/payment/cart/item-count');

  protected readonly formatAmount = formatAmount;

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly added = signal<string | null>(null);

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { timeZone: 'UTC' });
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
      this.products.reload();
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
      this.products.reload();
      this.pending.set(false);
    }
  }
}
