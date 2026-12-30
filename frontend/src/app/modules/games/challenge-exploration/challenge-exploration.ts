import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveExplorationPositionDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class ChallengeExploration {
  private readonly http = inject(HttpClient);

  // Games saves the position through Exploration and records the challenges discovered around it.
  async savePosition(dto: SaveExplorationPositionDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/games/exploration/position', dto));
  }
}
