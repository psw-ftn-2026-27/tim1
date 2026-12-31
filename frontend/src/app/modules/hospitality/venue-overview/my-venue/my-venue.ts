import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { VenueDto } from '../../api/hospitality-api-types';
import { VENUE_TYPE_LABELS } from '../../hospitality-labels';
import { VenueCapacity } from '../venue-capacity/venue-capacity';
import { VenueOverview } from '../venue-overview';

@Component({
  imports: [Map, RouterLink, VenueCapacity],
  selector: 'app-my-venue',
  styleUrl: './my-venue.scss',
  templateUrl: './my-venue.html',
})
export class MyVenue {
  private readonly venueOverview = inject(VenueOverview);

  protected readonly venueTypeLabels = VENUE_TYPE_LABELS;

  protected readonly venue = httpResource<VenueDto>(() => '/api/hospitality/venues/mine');

  protected readonly pins = computed(() => {
    const venue = this.venue.value();
    return venue ? [{ latitude: venue.latitude, longitude: venue.longitude }] : [];
  });

  protected readonly editingCapacity = signal(false);
  protected readonly capacityPending = signal(false);
  protected readonly capacityError = signal<string | null>(null);

  protected changeEditing(editing: boolean): void {
    this.editingCapacity.set(editing);
    this.capacityError.set(null);
  }

  protected async changeHourlyCapacity(hourlyCapacity: number): Promise<void> {
    this.capacityPending.set(true);
    this.capacityError.set(null);
    try {
      await this.venueOverview.changeHourlyCapacity({ hourlyCapacity });
      this.editingCapacity.set(false);
      this.venue.reload();
    } catch (failure) {
      // Forma ostaje otvorena sa unetim brojem
      this.capacityError.set(serverMessage(failure, 'Kapacitet nije sačuvan. Pokušajte ponovo.'));
    } finally {
      this.capacityPending.set(false);
    }
  }
}
