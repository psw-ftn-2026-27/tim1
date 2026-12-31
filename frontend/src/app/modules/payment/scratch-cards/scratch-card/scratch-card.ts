import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { serverMessage } from '../../../../shared/util/server-message';
import { CartDto, ScratchCardDto, ScratchCouponDto } from '../../api/payment-api-types';
import { ScratchCoupon } from '../scratch-coupon/scratch-coupon';
import { ScratchLayer } from '../scratch-layer/scratch-layer';
import { ScratchCards } from '../scratch-cards';

@Component({
  imports: [RouterLink, RouterLinkActive, ScratchCoupon, ScratchLayer],
  selector: 'app-scratch-card',
  styleUrl: './scratch-card.scss',
  templateUrl: './scratch-card.html',
})
export class ScratchCard {
  private readonly scratchCards = inject(ScratchCards);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  protected readonly card = httpResource<ScratchCardDto>(() => '/api/payment/scratch-cards/today');

  protected readonly emailVerified = computed(() => this.auth.user()?.emailVerified ?? false);

  // Zahtev je poslat (prvim dodirom ili dugmetom) i nije pao
  protected readonly started = signal(false);
  // Ogrebano je oko 60% ili je izabrano otkrivanje bez grebanja
  protected readonly revealRequested = signal(false);
  protected readonly failed = signal(false);

  protected readonly coupon = computed(() =>
    this.card.hasValue() ? this.card.value().coupon : null,
  );

  // Ponuda zapamćena na prvi dodir: posle komande server može da vrati manji popust
  // (poslednji komad je podeljen), a tekst iznad kartice ne sme da se menja dok se grebe
  protected readonly offerAtStart = signal<ScratchCardDto | null>(null);

  // Grebanje je u toku: kartica sa slojem ostaje na ekranu dok sloj ne treba da nestane,
  // a sloj ne nestaje pre nego što nagrada stigne
  protected readonly scratching = computed(
    () => this.started() && !(this.revealRequested() && this.coupon() !== null),
  );

  // Korpa se čita da se tura koja je već u njoj ne dodaje ponovo
  protected readonly cart = httpResource<CartDto>(() => '/api/payment/cart');

  protected readonly applying = signal(false);
  protected readonly applyError = signal<string | null>(null);

  // Server šalje datum bez vremena, pa se čita i prikazuje u UTC da se dan ne pomeri
  protected formatDate(isoDate: string): string {
    return new Date(isoDate).toLocaleDateString('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  protected weekday(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB', {
      weekday: 'long',
      timeZone: 'Europe/Belgrade',
    });
  }

  // Šalje se samo prvi put; posle komande kartica se ponovo čita, i kad zahtev ne uspe
  protected async scratch(): Promise<void> {
    if (this.started()) {
      return;
    }
    this.offerAtStart.set(this.card.value() ?? null);
    this.started.set(true);
    this.revealRequested.set(false);
    this.failed.set(false);
    try {
      await this.scratchCards.scratchToday();
    } catch {
      this.started.set(false);
      this.offerAtStart.set(null);
      this.failed.set(true);
    } finally {
      this.card.reload();
    }
  }

  protected revealWithoutScratching(): void {
    void this.scratch();
    this.revealRequested.set(true);
  }

  // Dodaje turu iz kupona u korpu, ako već nije u njoj, pamti kupon na korpi i otvara je
  protected async applyCoupon(coupon: ScratchCouponDto): Promise<void> {
    this.applying.set(true);
    this.applyError.set(null);
    try {
      const inCart = this.cart
        .value()
        ?.items.some((item) => item.type === 'Tour' && item.entityId === coupon.tourId);
      if (!inCart) {
        await this.scratchCards.addToCart({ type: 'Tour', entityId: coupon.tourId });
      }
      await this.scratchCards.applyCoupon({ code: coupon.code });
      await this.router.navigate(['/payment/cart']);
    } catch (failure) {
      this.applyError.set(serverMessage(failure, 'Could not apply the coupon to your cart.'));
      // Korpa je možda promenjena na drugom mestu, pa sledeći pokušaj kreće od novog stanja
      this.cart.reload();
    } finally {
      this.applying.set(false);
    }
  }
}
