import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveSocialChallengePositionDto } from '../api/games-api-types';

const BASE_URL = '/api/games/play/social-challenges';

@Injectable({ providedIn: 'root' })
export class SocialChallengeParticipation {
  private readonly http = inject(HttpClient);

  async savePosition(position: SaveSocialChallengePositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/position`, position));
  }

  async activate(challengeId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${challengeId}/activate`, {}));
  }

  async checkPresence(challengeId: string, executionId: string): Promise<void> {
    const url = `${BASE_URL}/${challengeId}/executions/${executionId}/presence`;
    await firstValueFrom(this.http.post<void>(url, {}));
  }
}
