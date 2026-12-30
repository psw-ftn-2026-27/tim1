import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PublishGastroChallengeDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class GastroChallengeManagement {
  private readonly http = inject(HttpClient);

  // Returns the id of the new challenge.
  async publish(dto: PublishGastroChallengeDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/games/gastro-challenges', dto));
  }
}
