import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateTourReviewDto, UpdateTourReviewDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-reviews';

@Injectable({ providedIn: 'root' })
export class TourReviewing {
  private readonly http = inject(HttpClient);

  // The server checks that the tour was bought, walked far enough and recently enough.
  async create(dto: CreateTourReviewDto): Promise<void> {
    await firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  // The same conditions as for writing the review hold for changing it.
  async update(id: string, dto: UpdateTourReviewDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BASE_URL}/${id}`, dto));
  }

  async uploadImage(file: File): Promise<string> {
    const body = new FormData();
    body.append('file', file);
    return firstValueFrom(this.http.post<string>(`${BASE_URL}/images`, body));
  }
}
