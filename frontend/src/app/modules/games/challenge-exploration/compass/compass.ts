import { Component, computed, input } from '@angular/core';
import { CompassDirection, CompassReadingDto, DistanceBand } from '../../api/games-api-types';

// The needle's rotation clockwise from north, and the short label of each direction.
const ANGLES: Record<CompassDirection, number> = {
  North: 0,
  NorthEast: 45,
  East: 90,
  SouthEast: 135,
  South: 180,
  SouthWest: 225,
  West: 270,
  NorthWest: 315,
};

const SHORT_NAMES: Record<CompassDirection, string> = {
  North: 'N',
  NorthEast: 'NE',
  East: 'E',
  SouthEast: 'SE',
  South: 'S',
  SouthWest: 'SW',
  West: 'W',
  NorthWest: 'NW',
};

const BANDS: Record<DistanceBand, string> = {
  Near: 'near, up to 1 km',
  Medium: 'medium, 1 to 3 km',
  Far: 'far, over 3 km',
};

// A compass that shows only a rough direction and distance, never where the target is. The
// exploration map uses it for undiscovered challenges; a location challenge attempt can use it
// for its hidden points.
@Component({
  selector: 'app-compass',
  templateUrl: './compass.html',
  styleUrl: './compass.scss',
})
export class Compass {
  readonly reading = input.required<CompassReadingDto | null>();
  // What the compass says when there is nothing to point to.
  readonly emptyMessage = input('There is nothing left to find.');

  protected readonly rotation = computed(() => {
    const reading = this.reading();
    return `rotate(${reading === null ? 0 : ANGLES[reading.direction]}deg)`;
  });

  protected readonly label = computed(() => {
    const reading = this.reading();
    return reading === null ? '' : `${SHORT_NAMES[reading.direction]} · ${BANDS[reading.band]}`;
  });
}
