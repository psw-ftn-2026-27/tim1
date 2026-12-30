import { Component, input, signal } from '@angular/core';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { formatAmount } from '../../../../shared/util/format-amount';
import { formatDate } from '../../../../shared/util/format-date';
import { DecidedRequestDto, WalletRequestStatus } from '../../api/payment-api-types';
import { RiskBadge } from '../risk-badge/risk-badge';
import { RiskDetails } from '../risk-details/risk-details';

const STATUS_LABELS: Record<WalletRequestStatus, string> = {
  Pending: 'na čekanju',
  Approved: 'odobren',
  Rejected: 'odbijen',
};

const STATUS_BADGES: Record<WalletRequestStatus, string> = {
  Pending: 'badge--warning',
  Approved: 'badge--success',
  Rejected: 'badge--danger',
};

@Component({
  imports: [RiskBadge, RiskDetails, UserLink],
  selector: 'app-decided-request-list',
  styleUrl: './decided-request-list.scss',
  templateUrl: './decided-request-list.html',
})
export class DecidedRequestList {
  readonly requests = input.required<DecidedRequestDto[]>();

  // Najviše jedan red je otvoren
  protected readonly openId = signal<string | null>(null);

  protected readonly formatAmount = formatAmount;
  protected readonly formatDate = formatDate;

  protected statusLabel(status: WalletRequestStatus): string {
    return STATUS_LABELS[status];
  }

  protected statusBadge(status: WalletRequestStatus): string {
    return STATUS_BADGES[status];
  }

  protected toggle(id: string): void {
    this.openId.set(this.openId() === id ? null : id);
  }
}
