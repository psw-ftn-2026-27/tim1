import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveEntryDto } from '../api/games-api-types';

const BASE_URL = '/api/games/gastro-challenges';

@Injectable({ providedIn: 'root' })
export class GastroChallengeEntries {
  private readonly http = inject(HttpClient);

  async enter(challengeId: string, dto: SaveEntryDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${challengeId}/entries`, dto));
  }

  async change(challengeId: string, dto: SaveEntryDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${challengeId}/entries/mine`, dto));
  }

  // The backend serves this from its ChallengeImages group; it lives here because the form
  // of this group uploads the photo. Returns the id of the new image.
  async uploadImage(file: File): Promise<string> {
    const body = new FormData();
    body.append('file', file);
    return firstValueFrom(this.http.post<string>('/api/games/images', body));
  }
}
