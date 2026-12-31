import { httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map } from '../../../../shared/ui/map/map';
import { VenueAwardDto, VenueDto } from '../../api/hospitality-api-types';
import { VENUE_TYPE_LABELS } from '../../hospitality-labels';

@Component({
  imports: [Map, RouterLink],
  selector: 'app-my-venue',
  styleUrl: './my-venue.scss',
  templateUrl: './my-venue.html',
})
export class MyVenue {
  protected readonly venueTypeLabels = VENUE_TYPE_LABELS;

  protected readonly venue = httpResource<VenueDto>(() => '/api/hospitality/venues/mine');

  // A separate request, so that its failure does not affect the venue data.
  protected readonly awards = httpResource<VenueAwardDto[]>(
    () => '/api/hospitality/venues/mine/awards',
  );

  protected readonly pins = computed(() => {
    const venue = this.venue.value();
    return venue ? [{ latitude: venue.latitude, longitude: venue.longitude }] : [];
  });

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { dateStyle: 'medium' });
  }
}
