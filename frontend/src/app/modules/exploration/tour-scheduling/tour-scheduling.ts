import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BookTourDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-bookings';

@Injectable({ providedIn: 'root' })
export class TourScheduling {
  private readonly http = inject(HttpClient);

  // "Zakaži u ovom terminu": a new booking at the suggested departure.
  async book(dto: BookTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(BASE_URL, dto));
  }

  async declineSuggestion(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/decline-suggestion`, {}));
  }

  async cancel(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/cancel`, {}));
  }
}
