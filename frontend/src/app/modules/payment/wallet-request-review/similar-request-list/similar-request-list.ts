import { Component, input } from '@angular/core';
import { formatAmount } from '../../../../shared/util/format-amount';
import { formatDate } from '../../../../shared/util/format-date';
import { SimilarRequestDto, WalletRequestStatus } from '../../api/payment-api-types';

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
  selector: 'app-similar-request-list',
  styleUrl: './similar-request-list.scss',
  templateUrl: './similar-request-list.html',
})
export class SimilarRequestList {
  readonly requests = input.required<SimilarRequestDto[]>();

  protected readonly formatAmount = formatAmount;
  protected readonly formatDate = formatDate;

  protected percent(similarity: number): string {
    return `${Math.round(similarity * 100)}%`;
  }

  protected statusLabel(status: WalletRequestStatus): string {
    return STATUS_LABELS[status];
  }

  protected statusBadge(status: WalletRequestStatus): string {
    return STATUS_BADGES[status];
  }
}
