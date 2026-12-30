import { Component, input, output, signal } from '@angular/core';
import { LinkedVenueDto, PremiumVenueDto } from '../../api/exploration-api-types';

// The Venue section of a keypoint: shows the linked venue and lets the author pick a premium one.
@Component({
  selector: 'app-keypoint-venue',
  styleUrl: './keypoint-venue.scss',
  templateUrl: './keypoint-venue.html',
})
export class KeypointVenue {
  // Null when the keypoint is not linked.
  readonly linkedVenue = input.required<LinkedVenueDto | null>();
  // Null while the list is loading or could not be loaded.
  readonly venues = input.required<PremiumVenueDto[] | null>();
  readonly error = input<string | null>(null);
  readonly pending = input(false);

  readonly venueSelected = output<string>();
  readonly unlink = output<void>();

  // Link venue and Change open the list; Select and Cancel close it.
  protected readonly choosing = signal(false);

  protected select(venue: PremiumVenueDto): void {
    this.choosing.set(false);
    this.venueSelected.emit(venue.id);
  }
}
