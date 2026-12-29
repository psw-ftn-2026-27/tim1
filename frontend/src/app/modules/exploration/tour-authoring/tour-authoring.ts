import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateTourDto,
  PublishTourDto,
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
