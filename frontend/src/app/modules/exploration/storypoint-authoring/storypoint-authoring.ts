import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AddStorypointDto, UpdateStorypointDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class StorypointAuthoring {
  private readonly http = inject(HttpClient);

  async add(tourId: string, dto: AddStorypointDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${tourId}/storypoints`, dto));
  }

  async update(tourId: string, storypointId: string, dto: UpdateStorypointDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/storypoints/${storypointId}`, dto),
    );
  }
}
