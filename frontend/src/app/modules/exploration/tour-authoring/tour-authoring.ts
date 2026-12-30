import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateTourDto,
  CreateTourFromSurveyDto,
  PublishTourDto,
  SetLegStoryDto,
  SetTourLengthDto,
  SetTransportTimesDto,
} from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourAuthoring {
  private readonly http = inject(HttpClient);

  async create(dto: CreateTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async createFromSurvey(surveyId: string, dto: CreateTourFromSurveyDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/from-survey/${surveyId}`, dto));
  }

  async publish(id: string, dto: PublishTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/publish`, dto));
  }

  async archive(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/archive`, {}));
  }

  async reactivate(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reactivate`, {}));
  }

  async removeKeypoint(tourId: string, keypointId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${tourId}/keypoints/${keypointId}`));
  }

  async setLegStory(tourId: string, keypointId: string, dto: SetLegStoryDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/keypoints/${keypointId}/leg-story`, dto),
    );
  }

  async removeLegStory(tourId: string, keypointId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${tourId}/keypoints/${keypointId}/leg-story`),
    );
  }

  async removeStorypoint(tourId: string, storypointId: string): Promise<void> {
    await firstValueFrom(
      this.http.delete<void>(`${BASE_URL}/${tourId}/storypoints/${storypointId}`),
    );
  }

  async setLength(tourId: string, dto: SetTourLengthDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${tourId}/length`, dto));
  }

  async setTransportTimes(tourId: string, dto: SetTransportTimesDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${tourId}/transport-times`, dto));
  }

  async setKeypointVisibility(
    tourId: string,
    keypointId: string,
    publiclyVisible: boolean,
  ): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/keypoints/${keypointId}/visibility`, {
        publiclyVisible,
      }),
    );
  }
}
