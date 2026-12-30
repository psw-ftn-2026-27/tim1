import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ScratchCouponDto } from '../../api/payment-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-scratch-coupon',
  styleUrl: './scratch-coupon.scss',
  templateUrl: './scratch-coupon.html',
})
export class ScratchCoupon {
  readonly coupon = input.required<ScratchCouponDto>();
  // Zahtev za primenu kupona traje
  readonly pending = input(false);

  readonly applyCoupon = output<void>();

  // Koliko je dana ostalo, računato po datumima u Srbiji, kao i sam rok
  protected readonly timeLeft = computed(() => {
    const serbianDate = (date: Date) =>
      Date.parse(date.toLocaleDateString('en-CA', { timeZone: 'Europe/Belgrade' }));
    const days = Math.round(
      (serbianDate(new Date(this.coupon().expiresAt)) - serbianDate(new Date())) / 86_400_000,
    );
    if (days <= 0) {
      return 'Expires today';
    }
    return days === 1 ? 'Expires tomorrow' : `Expires in ${days} days`;
  });

  // Rok se računa po srpskom vremenu, pa se tako i prikazuje
  protected formatExpiry(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      hour: '2-digit',
      minute: '2-digit',
      timeZone: 'Europe/Belgrade',
    });
  }
}
