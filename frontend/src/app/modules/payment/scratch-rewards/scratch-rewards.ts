import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { OfferRewardDto } from '../api/payment-api-types';

@Injectable({ providedIn: 'root' })
export class ScratchRewards {
  private readonly http = inject(HttpClient);

  async offerReward(dto: OfferRewardDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/payment/scratch-rewards', dto));
  }

  async withdrawReward(rewardId: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`/api/payment/scratch-rewards/${rewardId}/withdraw`, {}),
    );
  }
}
