import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { formatAmount } from '../../../../shared/util/format-amount';
import { formatDate } from '../../../../shared/util/format-date';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  DecidedRequestDto,
  PendingRequestDto,
  RiskLevel,
  SimilarRequestDto,
} from '../../api/payment-api-types';
import { DecidedRequestList } from '../decided-request-list/decided-request-list';
import { RiskBadge } from '../risk-badge/risk-badge';
import { RiskDetails } from '../risk-details/risk-details';
import { SimilarRequestList } from '../similar-request-list/similar-request-list';
import { WalletRequestReview } from '../wallet-request-review';

const LEVEL_NAMES: Record<RiskLevel, string> = {
  Low: 'nizak',
  Medium: 'srednji',
  High: 'visok',
  Unknown: 'nepoznat',
};

// Odluka koju je administrator pokušao: nivo koji je video stranica pamti dok se odluka ne uspe ili ne odustane
interface Attempt {
  id: string;
  action: 'approve' | 'reject';
  seenLevel: RiskLevel;
}

@Component({
  imports: [DecidedRequestList, FormField, RiskBadge, RiskDetails, RouterLink, SimilarRequestList, UserLink],
  selector: 'app-wallet-requests',
  styleUrl: './wallet-requests.scss',
  templateUrl: './wallet-requests.html',
})
export class WalletRequests {
  private readonly walletRequestReview = inject(WalletRequestReview);

  protected readonly pageSize = 20;
  protected readonly page = signal(1);

  protected readonly pendingRequests = httpResource<PendingRequestDto[]>(
    () => '/api/payment/wallet/requests/pending',
  );
  protected readonly decidedRequests = httpResource<PageResult<DecidedRequestDto>>(
    () => `/api/payment/wallet/requests/decided?page=${this.page()}&pageSize=${this.pageSize}`,
  );

  // Slični rešeni zahtevi samo za otvoreni red; vrsta zahteva bira adresu
  protected readonly similarRequests = httpResource<SimilarRequestDto[]>(() => {
    const id = this.openId();
    if (id === null) {
      return undefined;
    }
    const request = this.pendingRequests.value()?.find((r) => r.id === id);
    if (request === undefined) {
      return undefined;
    }
    const kind = request.type === 'TopUp' ? 'top-ups' : 'withdrawals';
    return `/api/payment/wallet/requests/${kind}/${id}/similar`;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly saved = signal(false);

  // Najviše jedan red je otvoren; red se nalazi po identifikatoru zahteva
  protected readonly openId = signal<string | null>(null);
  // Red čija sekcija pokazuje polje za razlog odbijanja
  protected readonly rejectingId = signal<string | null>(null);
  // Poslednja odluka koja nije uspela
  protected readonly failedAttempt = signal<Attempt | null>(null);

  protected readonly rejectForm = form(signal({ reason: '' }), (path) => {
    required(path.reason, { message: 'Razlog je obavezan.' });
  });

  // Rizik se promenio kada se nivo zahteva u ponovo učitanoj listi razlikuje od zapamćenog
  protected readonly riskChange = computed(() => {
    const attempt = this.failedAttempt();
    if (attempt === null || this.pendingRequests.status() !== 'resolved') {
      return null;
    }
    const request = this.pendingRequests.value()?.find((r) => r.id === attempt.id);
    if (request === undefined || request.risk.level === attempt.seenLevel) {
      return null;
    }
    return {
      id: attempt.id,
      action: attempt.action,
      was: LEVEL_NAMES[attempt.seenLevel],
      now: LEVEL_NAMES[request.risk.level],
      nowLevel: request.risk.level,
    };
  });

  protected readonly formatAmount = formatAmount;
  protected readonly formatDate = formatDate;

  protected toggle(id: string): void {
    this.openId.set(this.openId() === id ? null : id);
  }

  protected startReject(id: string): void {
    if (this.openId() !== id) {
      this.rejectForm().reset({ reason: '' });
    }
    this.openId.set(id);
    this.rejectingId.set(id);
  }

  protected cancel(): void {
    this.failedAttempt.set(null);
    this.openId.set(null);
    this.rejectingId.set(null);
    this.rejectForm().reset({ reason: '' });
  }

  protected goToPage(page: number): void {
    this.page.set(page);
  }

  // Klik na "Odobri" ili "Odbij" šalje nivo koji je administrator video u listi
  protected approve(request: PendingRequestDto): Promise<void> {
    return this.decide(request, 'approve', request.risk.level);
  }

  protected submitReject(event: Event, request: PendingRequestDto): Promise<void> {
    event.preventDefault();
    return this.decide(request, 'reject', request.risk.level);
  }

  // "Ipak odobri" i "Ipak odbij" šalju novi nivo
  protected confirmChange(request: PendingRequestDto, action: 'approve' | 'reject'): Promise<void> {
    return this.decide(request, action, request.risk.level);
  }

  private async decide(
    request: PendingRequestDto,
    action: 'approve' | 'reject',
    seenLevel: RiskLevel,
  ): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.saved.set(false);
    try {
      if (action === 'approve') {
        const dto = { seenLevel };
        if (request.type === 'TopUp') {
          await this.walletRequestReview.approveTopUp(request.id, dto);
        } else {
          await this.walletRequestReview.approveWithdrawal(request.id, dto);
        }
      } else {
        const dto = { reason: this.rejectForm.reason().value(), seenLevel };
        if (request.type === 'TopUp') {
          await this.walletRequestReview.rejectTopUp(request.id, dto);
        } else {
          await this.walletRequestReview.rejectWithdrawal(request.id, dto);
        }
      }
      this.failedAttempt.set(null);
      this.openId.set(null);
      this.rejectingId.set(null);
      this.rejectForm().reset({ reason: '' });
      this.page.set(1);
      this.saved.set(true);
    } catch (failure) {
      this.error.set(
        serverMessage(failure, action === 'approve' ? 'Zahtev nije odobren.' : 'Zahtev nije odbijen.'),
      );
      this.failedAttempt.set({ id: request.id, action, seenLevel });
      this.openId.set(request.id);
    } finally {
      this.pendingRequests.reload();
      this.similarRequests.reload();
      this.decidedRequests.reload();
      this.pending.set(false);
    }
  }
}
