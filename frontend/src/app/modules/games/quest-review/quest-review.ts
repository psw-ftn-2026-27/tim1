import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ReturnQuestForRevisionDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class QuestReview {
  private readonly http = inject(HttpClient);

  publish(id: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>('/api/games/quests/review/' + id + '/publish', null),
    );
  }

  returnForRevision(id: string, dto: ReturnQuestForRevisionDto): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/games/quests/review/' + id + '/return', dto));
  }
}
