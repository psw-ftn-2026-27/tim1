import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ConfirmQuestLocationDto, SubmitQuestQuizAnswerDto } from '../api/games-api-types';

const baseUrl = '/api/games/quests/play';

@Injectable({ providedIn: 'root' })
export class QuestPlaying {
  private readonly http = inject(HttpClient);

  start(questId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(baseUrl + '/' + questId + '/start', null));
  }

  submitQuizAnswer(attemptId: string, dto: SubmitQuestQuizAnswerDto): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(baseUrl + '/attempts/' + attemptId + '/answer', dto),
    );
  }

  confirmLocation(attemptId: string, dto: ConfirmQuestLocationDto): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(baseUrl + '/attempts/' + attemptId + '/confirm-location', dto),
    );
  }

  abandon(attemptId: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(baseUrl + '/attempts/' + attemptId + '/abandon', null),
    );
  }
}
