import { Component, input, output } from '@angular/core';
import { VenueNoticeDto } from '../../api/hospitality-api-types';
import { NOTICE_STATUS_BADGES, NOTICE_STATUS_LABELS } from '../../hospitality-labels';

// Jedna najava na stranici „Najave“. Stranica drži koja najava čeka potvrdu odbijanja i šalje komande.
@Component({
  selector: 'app-notice-row',
  styleUrl: './notice-row.scss',
  templateUrl: './notice-row.html',
})
export class NoticeRow {
  readonly notice = input.required<VenueNoticeDto>();
  readonly confirmingReject = input(false);
  readonly pending = input(false);

  readonly confirmed = output<VenueNoticeDto>();
  readonly rejectRequested = output<VenueNoticeDto>();
  readonly rejectConfirmed = output<VenueNoticeDto>();
  readonly rejectDismissed = output<void>();

  protected readonly statusLabels = NOTICE_STATUS_LABELS;
  protected readonly statusBadges = NOTICE_STATUS_BADGES;
}
