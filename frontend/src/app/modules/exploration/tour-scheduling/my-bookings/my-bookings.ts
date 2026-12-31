import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourBookingDto } from '../../api/exploration-api-types';
import { BookingCard } from '../booking-card/booking-card';
import { TourScheduling } from '../tour-scheduling';

@Component({
  imports: [BookingCard, RouterLink],
  selector: 'app-my-bookings',
  styleUrl: './my-bookings.scss',
  templateUrl: './my-bookings.html',
})
export class MyBookings {
  private readonly tourScheduling = inject(TourScheduling);

  protected readonly bookings = httpResource<TourBookingDto[]>(() => '/api/exploration/tour-bookings');

  // The booking whose cancellation waits for "Da, otkaži" or "Ne".
  protected readonly confirmingId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // "Zakaži u ovom terminu": the same tour, people and transport at the suggested departure.
  protected bookSuggestion(booking: TourBookingDto): Promise<void> {
    const suggestion = booking.suggestion!;
    return this.run(
      () =>
        this.tourScheduling.book({
          tourId: booking.tourId,
          date: suggestion.date,
          departure: suggestion.departure,
          transport: booking.transport,
          people: booking.people,
        }),
      'Zakazivanje nije uspelo.',
    );
  }

  protected declineSuggestion(booking: TourBookingDto): Promise<void> {
    return this.run(() => this.tourScheduling.declineSuggestion(booking.id), 'Predlog nije odbijen.');
  }

  protected cancel(booking: TourBookingDto): Promise<void> {
    return this.run(() => this.tourScheduling.cancel(booking.id), 'Zakazivanje nije otkazano.');
  }

  // Every command leaves the tourist on the page with the list loaded again.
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
      this.bookings.reload();
    }
  }
}
