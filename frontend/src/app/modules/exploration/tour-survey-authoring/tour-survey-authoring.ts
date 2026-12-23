import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateTourSurveyDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-surveys';

@Injectable({ providedIn: 'root' })
export class TourSurveyAuthoring {
  private readonly http = inject(HttpClient);

  async create(dto: CreateTourSurveyDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async close(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/close`, {}));
  }

  async reopen(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reopen`, {}));
  }

  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${id}`));
  }
}
