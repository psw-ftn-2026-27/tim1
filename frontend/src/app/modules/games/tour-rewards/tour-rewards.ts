import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TourRewardDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class TourRewards {
  private readonly http = inject(HttpClient);

  claim(sessionId: string): Promise<TourRewardDto> {
    return firstValueFrom(
      this.http.post<TourRewardDto>(`/api/games/tour-rewards/${sessionId}/claim`, null),
    );
  }
}
