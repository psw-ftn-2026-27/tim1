import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SubmitApplicationDto } from '../api/hospitality-api-types';

@Injectable({ providedIn: 'root' })
export class PartnershipApplying {
  private readonly http = inject(HttpClient);

  async submit(dto: SubmitApplicationDto): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/hospitality/applications', dto));
  }
}
