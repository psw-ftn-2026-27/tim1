import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveLocationChallengePositionDto } from '../api/games-api-types';

const BASE_URL = '/api/games/location-challenges';

@Injectable({ providedIn: 'root' })
export class LocationChallengeSolving {
  private readonly http = inject(HttpClient);

  async savePosition(position: SaveLocationChallengePositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/position`, position));
  }

  async activate(challengeId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${challengeId}/activate`, {}));
  }

  async checkLocation(challengeId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${challengeId}/attempt/check`, {}));
  }
}
