import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TourSearchDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tours';

@Injectable({ providedIn: 'root' })
export class TourBrowsing {
  private readonly http = inject(HttpClient);

  // Saves a search with a chosen point and radius; the server counts the tours it finds.
  async recordLocationSearch(dto: TourSearchDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/location-searches`, dto));
  }
}
