import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class PremiumSubscriptions {
  private readonly http = inject(HttpClient);

  async startTrial(): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/premium-subscription/trial', null));
  }

  async payMonth(): Promise<void> {
    await firstValueFrom(
      this.http.post<void>('/api/payment/premium-subscription/paid-months', null),
    );
  }
}
