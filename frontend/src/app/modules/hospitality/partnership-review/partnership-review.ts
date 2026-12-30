import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AcceptApplicationDto, RejectApplicationDto } from '../api/hospitality-api-types';

const BASE_URL = '/api/hospitality/applications';

@Injectable({ providedIn: 'root' })
export class PartnershipReview {
  private readonly http = inject(HttpClient);

  async accept(id: string, dto: AcceptApplicationDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/accept`, dto));
  }

  async reject(id: string, dto: RejectApplicationDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/reject`, dto));
  }

  async resendInvitation(id: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${id}/invitation`, null));
  }
}
