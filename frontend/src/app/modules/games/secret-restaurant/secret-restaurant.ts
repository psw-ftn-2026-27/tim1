import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { GuessPlaceDto } from '../api/games-api-types';

const BASE_URL = '/api/games/secret-restaurant';

@Injectable({ providedIn: 'root' })
export class SecretRestaurant {
  private readonly http = inject(HttpClient);

  async start(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/today/start`, {}));
  }

  async guess(dto: GuessPlaceDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/today/guesses`, dto));
  }

  async requestDirections(roundId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/rounds/${roundId}/directions`, {}));
  }

  async arrive(roundId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/rounds/${roundId}/arrival`, {}));
  }
}
