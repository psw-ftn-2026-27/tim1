import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TourSurveyResponseDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-surveys';

@Injectable({ providedIn: 'root' })
export class TourSurveyResponding {
  private readonly http = inject(HttpClient);

  async addResponse(id: string, dto: TourSurveyResponseDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/response`, dto));
  }

  async changeResponse(id: string, dto: TourSurveyResponseDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}/response`, dto));
  }

  async deleteResponse(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}/response`));
  }
}
