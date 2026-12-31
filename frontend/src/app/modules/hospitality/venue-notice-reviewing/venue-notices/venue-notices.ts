import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { serverMessage } from '../../../../shared/util/server-message';
import { VenueNoticeDto, VenueNoticesDayDto } from '../../api/hospitality-api-types';
import { NoticeRow } from '../notice-row/notice-row';
import { VenueNoticeReviewing } from '../venue-notice-reviewing';

function twoDigits(value: number): string {
  return value.toString().padStart(2, '0');
}

// Polje za datum drži lokalni dan kao "yyyy-MM-dd".
function localToday(): string {
  const now = new Date();
  return `${now.getFullYear()}-${twoDigits(now.getMonth() + 1)}-${twoDigits(now.getDate())}`;
}

@Component({
  imports: [FormField, NoticeRow],
  selector: 'app-venue-notices',
  styleUrl: './venue-notices.scss',
  templateUrl: './venue-notices.html',
})
export class VenueNotices {
  private readonly venueNoticeReviewing = inject(VenueNoticeReviewing);

  protected readonly dayForm = form(signal({ day: localToday() }));

  protected readonly notices = httpResource<VenueNoticesDayDto>(() => {
    const { day } = this.dayForm().value();
    return day === '' ? undefined : `/api/hospitality/venues/mine/notices?day=${day}`;
  });

  // Najava čije odbijanje čeka „Da, odbij“ ili „Ne“.
  protected readonly confirmingId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected confirm(notice: VenueNoticeDto): Promise<void> {
    return this.run(() => this.venueNoticeReviewing.confirm(notice.id), 'Najava nije potvrđena.');
  }

  protected reject(notice: VenueNoticeDto): Promise<void> {
    return this.run(() => this.venueNoticeReviewing.reject(notice.id), 'Najava nije odbijena.');
  }

  protected formatHour(hour: number): string {
    return `${twoDigits(hour)}:00`;
  }

  // Posle svake komande vlasnik ostaje na istom danu, a spisak se ponovo učita.
  private async run(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
      this.confirmingId.set(null);
      this.notices.reload();
    }
  }
}
