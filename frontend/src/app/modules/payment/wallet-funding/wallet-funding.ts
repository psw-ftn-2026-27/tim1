import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RequestTopUpDto, RequestWithdrawalDto, TopUpOutcomeDto } from '../api/payment-api-types';

const BASE_URL = '/api/payment/wallet';

@Injectable({ providedIn: 'root' })
export class WalletFunding {
  private readonly http = inject(HttpClient);

  async requestTopUp(dto: RequestTopUpDto): Promise<TopUpOutcomeDto> {
    return await firstValueFrom(this.http.post<TopUpOutcomeDto>(`${BASE_URL}/top-up-requests`, dto));
  }

  async requestWithdrawal(dto: RequestWithdrawalDto): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/withdrawal-requests`, dto));
  }
}
