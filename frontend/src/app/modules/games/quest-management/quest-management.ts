import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  QuestStatus,
  ReorderQuestStepsDto,
  SaveQuestDto,
  SaveQuestLocationStepDto,
  SaveStartingQuizDto,
} from '../api/games-api-types';

const url = '/api/games/quests';

export const questStatusLabel: Record<QuestStatus, string> = {
  Draft: 'Draft',
  SubmittedForReview: 'Submitted for review',
  Returned: 'Returned for revision',
  Published: 'Published',
};

@Injectable({ providedIn: 'root' })
export class QuestManagement {
  private readonly http = inject(HttpClient);

  create(dto: SaveQuestDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(url, dto));
  }

  update(id: string, dto: SaveQuestDto): Promise<void> {
    return firstValueFrom(this.http.put<void>(url + '/' + id, dto));
  }

  saveStartingQuiz(id: string, dto: SaveStartingQuizDto): Promise<void> {
    return firstValueFrom(this.http.put<void>(url + '/' + id + '/starting-quiz', dto));
  }

  addLocationStep(id: string, dto: SaveQuestLocationStepDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(url + '/' + id + '/steps', dto));
  }

  updateLocationStep(id: string, stepId: string, dto: SaveQuestLocationStepDto): Promise<void> {
    return firstValueFrom(this.http.put<void>(url + '/' + id + '/steps/' + stepId, dto));
  }

  removeLocationStep(id: string, stepId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(url + '/' + id + '/steps/' + stepId));
  }

  reorderSteps(id: string, dto: ReorderQuestStepsDto): Promise<void> {
    return firstValueFrom(this.http.put<void>(url + '/' + id + '/steps/order', dto));
  }

  submitForReview(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(url + '/' + id + '/submit', null));
  }

  uploadPhoto(id: string, file: File): Promise<string> {
    const formData = new FormData();
    formData.append('file', file);
    return firstValueFrom(this.http.post<string>(url + '/' + id + '/photos', formData));
  }
}
