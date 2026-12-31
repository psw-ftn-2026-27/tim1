import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RecordTastingDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class GastroChallengeBrowsing {
  private readonly http = inject(HttpClient);

  // The backend serves this from its GastroChallengeEntries group; it lives here because the
  // owner withdraws the entry on the challenge's page.
  async withdrawEntry(challengeId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`/api/games/gastro-challenges/${challengeId}/entries/mine`),
    );
  }

  // The backend serves this from its GastroChallengeTasting group; it lives here because the
  // explorer records a tasting on the challenge's page. Returns the id of the new comparison,
  // or null after the first tasting, which has nothing to be compared with.
  async recordTasting(challengeId: string, dto: RecordTastingDto): Promise<string | null> {
    return firstValueFrom(
      this.http.post<string | null>(`/api/games/gastro-challenges/${challengeId}/tastings`, dto),
    );
  }
}
