import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BookTourDto } from '../api/exploration-api-types';

@Injectable({ providedIn: 'root' })
export class DeparturePlanning {
  private readonly http = inject(HttpClient);

  // The server serves the booking from its TourScheduling group; the plan page books from here.
  async book(dto: BookTourDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/exploration/tour-bookings', dto));
  }
}
