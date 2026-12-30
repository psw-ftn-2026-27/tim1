import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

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
}
