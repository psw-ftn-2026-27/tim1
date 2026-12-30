import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChooseBetterDishDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class GastroChallengeTasting {
  private readonly http = inject(HttpClient);

  async chooseBetterDish(challengeId: string, dto: ChooseBetterDishDto): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(
        `/api/games/gastro-challenges/${challengeId}/comparisons/pending/choice`,
        dto,
      ),
    );
  }
}
