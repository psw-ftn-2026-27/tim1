import { DatePipe } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { NoticeStatus, TourBookingDto } from '../../api/exploration-api-types';

const STATUS_LABELS: Record<NoticeStatus, string> = {
  Pending: 'na čekanju',
  Confirmed: 'potvrđena',
  Rejected: 'odbijena',
  Expired: 'istekla',
  Cancelled: 'otkazana',
};

// One booking with its notices. The page keeps which booking waits for the confirmation of its
// cancellation, and runs the commands.
@Component({
  imports: [DatePipe],
  selector: 'app-booking-card',
  styleUrl: './booking-card.scss',
  templateUrl: './booking-card.html',
})
export class BookingCard {
  readonly booking = input.required<TourBookingDto>();
  readonly confirmingCancel = input.required<boolean>();
  readonly pending = input(false);

  readonly bookSuggestion = output<TourBookingDto>();
  readonly declineSuggestion = output<TourBookingDto>();
  readonly cancelRequested = output<TourBookingDto>();
  readonly cancelConfirmed = output<TourBookingDto>();
  readonly cancelDismissed = output<void>();

  // The departure comes in UTC. A booking can be cancelled only before it, and only while a
  // notice is still open: a cancelled or rejected booking has nothing left to cancel.
  protected readonly cancellable = computed(
    () =>
      new Date(this.booking().departure).getTime() > Date.now() &&
      this.booking().notices.some(
        (notice) => notice.status === 'Pending' || notice.status === 'Confirmed',
      ),
  );

  protected statusLabel(status: NoticeStatus): string {
    return STATUS_LABELS[status];
  }
}
