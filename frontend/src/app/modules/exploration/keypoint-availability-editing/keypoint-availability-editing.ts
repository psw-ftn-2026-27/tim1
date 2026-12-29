import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AvailabilityDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class KeypointAvailabilityEditing {
  private readonly http = inject(HttpClient);

  async setAvailability(tourId: string, keypointId: string, dto: AvailabilityDto): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${BASE_URL}/${tourId}/keypoints/${keypointId}/availability`, dto),
    );
  }
}
