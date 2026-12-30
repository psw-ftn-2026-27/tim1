import { Component, computed, input, output } from '@angular/core';
import { DistanceRing as Ring, GuessablePlaceDto } from '../../api/games-api-types';
import { RING_NAMES } from '../guess-history/guess-history';

// The inner and the outer radius of each ring in meters. The last ring has no outer edge.
const RING_METERS: Record<Ring, { inner: number; outer: number }> = {
  Within300Meters: { inner: 0, outer: 300 },
  Within1Kilometer: { inner: 300, outer: 1000 },
  Within3Kilometers: { inner: 1000, outer: 3000 },
  Farther: { inner: 3000, outer: Infinity },
};

const METERS_PER_DEGREE = 111_195;

// Half of the drawing's side; the center of the drawing is the guessed place.
const HALF = 100;

// A small map around the guessed place: the ring in which the secret place is, and the other
// places as dots. The shared map cannot draw a circle, so this one is drawn as SVG.
@Component({
  selector: 'app-distance-ring',
  styleUrl: './distance-ring.scss',
  templateUrl: './distance-ring.html',
})
export class DistanceRing {
  readonly center = input.required<GuessablePlaceDto>();
  readonly ring = input.required<Ring>();
  readonly places = input.required<GuessablePlaceDto[]>();
  readonly triedIds = input.required<string[]>();
  readonly picked = output<string>();

  protected readonly ringName = computed(() => RING_NAMES[this.ring()]);

  // Every other place with its offset from the center in meters: east is right, north is up.
  private readonly offsets = computed(() => {
    const center = this.center().location;
    const eastScale = METERS_PER_DEGREE * Math.cos((center.latitude * Math.PI) / 180);
    return this.places()
      .filter((place) => !this.triedIds().includes(place.id))
      .map((place) => {
        const east = (place.location.longitude - center.longitude) * eastScale;
        const north = (place.location.latitude - center.latitude) * METERS_PER_DEGREE;
        return { place, east, north, distance: Math.hypot(east, north) };
      });
  });

  // How many meters reach the edge of the drawing: a little more than the ring's outer edge,
  // or than the farthest place when the ring has none.
  private readonly reach = computed(() => {
    const { outer } = RING_METERS[this.ring()];
    const farthest = Math.max(3500, ...this.offsets().map((offset) => offset.distance));
    return 1.1 * (outer === Infinity ? farthest : outer);
  });

  protected readonly innerRadius = computed(() => this.toDrawing(RING_METERS[this.ring()].inner));
  protected readonly outerRadius = computed(() =>
    Math.min(HALF, this.toDrawing(RING_METERS[this.ring()].outer)),
  );

  // The ring is one thick circle line between the inner and the outer radius.
  protected readonly bandRadius = computed(() => (this.innerRadius() + this.outerRadius()) / 2);
  protected readonly bandWidth = computed(() => this.outerRadius() - this.innerRadius());

  protected readonly dots = computed(() => {
    const { inner, outer } = RING_METERS[this.ring()];
    return this.offsets()
      .filter((offset) => offset.distance <= this.reach())
      .map((offset) => ({
        place: offset.place,
        x: this.toDrawing(offset.east),
        y: -this.toDrawing(offset.north),
        possible: offset.distance > inner && offset.distance <= outer,
      }));
  });

  protected readonly possible = computed(() => this.dots().filter((dot) => dot.possible));

  private toDrawing(meters: number): number {
    return (meters / this.reach()) * HALF;
  }
}
