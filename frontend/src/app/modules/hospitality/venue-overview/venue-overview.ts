import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChangeHourlyCapacityDto } from '../api/hospitality-api-types';

@Injectable({ providedIn: 'root' })
export class VenueOverview {
  private readonly http = inject(HttpClient);

  async changeHourlyCapacity(dto: ChangeHourlyCapacityDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/hospitality/venues/mine/capacity', dto));
  }
}
