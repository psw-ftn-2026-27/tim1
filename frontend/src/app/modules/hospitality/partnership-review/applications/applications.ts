import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { ApplicationStatus, PartnershipApplicationSummaryDto } from '../../api/hospitality-api-types';
import { STATUS_BADGES, STATUS_LABELS, VENUE_TYPE_LABELS } from '../../hospitality-labels';

@Component({
  imports: [RouterLink],
  selector: 'app-applications',
  styleUrl: './applications.scss',
  templateUrl: './applications.html',
})
export class Applications {
  protected readonly filters: { status: ApplicationStatus | null; label: string }[] = [
    { status: 'Pending', label: 'Na čekanju' },
    { status: 'Accepted', label: 'Prihvaćene' },
    { status: 'Rejected', label: 'Odbijene' },
    { status: null, label: 'Sve' },
  ];
  protected readonly venueTypeLabels = VENUE_TYPE_LABELS;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly statusBadges = STATUS_BADGES;

  protected readonly pageSize = 10;
  protected readonly page = signal(1);
  protected readonly status = signal<ApplicationStatus | null>('Pending');

  protected readonly applications = httpResource<PageResult<PartnershipApplicationSummaryDto>>(() => {
    const filter = this.status() === null ? '' : `&status=${this.status()}`;
    return `/api/hospitality/applications?page=${this.page()}&pageSize=${this.pageSize}${filter}`;
  });

  protected show(status: ApplicationStatus | null): void {
    this.status.set(status);
    this.page.set(1);
  }

  protected pageCount(totalCount: number): number {
    return Math.max(1, Math.ceil(totalCount / this.pageSize));
  }

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
