import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { StartTourExecutionDto } from '../api/exploration-api-types';

const BASE_URL = '/api/exploration/tour-executions';

@Injectable({ providedIn: 'root' })
export class TourExecuting {
  private readonly http = inject(HttpClient);

  // Starts a session of a purchased tour and returns its id.
  // The server reads the tourist's saved position itself.
  async start(dto: StartTourExecutionDto): Promise<string> {
    return firstValueFrom(this.http.post<string>(BASE_URL, dto));
  }

  async checkPosition(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/position-checks`, {}));
  }

  async complete(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/complete`, {}));
  }

  async abandon(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/abandon`, {}));
  }
}
