import { Component, WritableSignal, computed, input, output } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import {
  CoordinateDto,
  KeypointDto,
  StorypointDto,
  StorypointKind,
} from '../../api/exploration-api-types';

// The server accepts the same range.
const MIN_RADIUS_METERS = 20;
const MAX_RADIUS_METERS = 200;
const DEFAULT_RADIUS_METERS = 50;

export interface StorypointFormValue {
  keypointId: string;
  kind: StorypointKind;
  name: string;
  story: string;
  location: CoordinateDto;
  radiusMeters: number;
}

// What the form edits. The page owns it, so the page decides what the form starts with.
export interface StorypointFormModel {
  keypointId: string;
  kind: StorypointKind;
  name: string;
  story: string;
  location: CoordinateDto | null;
  radiusMeters: number | null;
}

export function newStorypointModel(keypointId: string): StorypointFormModel {
  return {
    keypointId,
    kind: 'AtKeypoint',
    name: '',
    story: '',
    location: null,
    radiusMeters: DEFAULT_RADIUS_METERS,
  };
}

export function createStorypointForm(model: WritableSignal<StorypointFormModel>) {
  return form(model, (path) => {
    validate(path.name, ({ value }) =>
      value().trim() === '' ? { kind: 'empty', message: 'Name is required.' } : null,
    );
    validate(path.story, ({ value }) =>
      value().trim() === '' ? { kind: 'empty', message: 'Story is required.' } : null,
    );
    validate(path.location, ({ value }) =>
      value() === null ? { kind: 'location', message: 'Click the map to choose the place.' } : null,
    );
    validate(path.radiusMeters, ({ value }) => {
      const radius = value();
      const allowed =
        radius !== null &&
        Number.isInteger(radius) &&
        radius >= MIN_RADIUS_METERS &&
        radius <= MAX_RADIUS_METERS;
      return allowed
        ? null
        : {
            kind: 'radius',
            message: `The radius is a whole number from ${MIN_RADIUS_METERS} to ${MAX_RADIUS_METERS} meters.`,
          };
    });
  });
}

@Component({
  imports: [FormField, Map, RouterLink],
  selector: 'app-storypoint-form',
  styleUrl: './storypoint-form.scss',
  templateUrl: './storypoint-form.html',
})
export class StorypointForm {
  readonly fields = input.required<ReturnType<typeof createStorypointForm>>();
  // The tour's keypoints: the choice in the form, and pins with a walking route on the map.
  readonly keypoints = input.required<KeypointDto[]>();
  // The tour's storypoints without the edited one, shown on the map with their circles.
  readonly otherStorypoints = input.required<StorypointDto[]>();
  readonly pending = input(false);
  // Where Cancel goes, as a routerLink value.
  readonly cancelLink = input.required<string[]>();
  readonly save = output<StorypointFormValue>();

  // Only the keypoints are on the route, so choosing a place does not measure it again.
  protected readonly routeRequest = computed(() => ({
    points: this.keypoints().map((keypoint) => keypoint.location),
    mode: 'Walking' as const,
  }));

  // The place chosen for this storypoint is the last pin. While the radius is not valid, it has
  // no circle.
  protected readonly mapPins = computed<MapPin[]>(() => {
    const pins: MapPin[] = [
      ...this.keypoints().map((keypoint) => keypoint.location),
      ...this.otherStorypoints().map((storypoint) => ({
        ...storypoint.location,
        kind: 'storypoint' as const,
        radiusMeters: storypoint.radiusMeters,
      })),
    ];
    const location = this.fields().location().value();
    if (location === null) {
      return pins;
    }
    const radius = this.fields().radiusMeters();
    const radiusMeters = radius.valid() ? radius.value() : null;
    const chosen: MapPin = { ...location, kind: 'storypoint' };
    return [...pins, radiusMeters === null ? chosen : { ...chosen, radiusMeters }];
  });

  protected pickLocation({ latitude, longitude }: MapPin): void {
    this.fields().location().value.set({ latitude, longitude });
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const state = this.fields()();
    const { location, radiusMeters, ...rest } = state.value();
    if (!state.valid()) {
      this.fields().name().markAsTouched();
      this.fields().story().markAsTouched();
      this.fields().location().markAsTouched();
      this.fields().radiusMeters().markAsTouched();
    }
    if (this.pending() || !state.valid() || location === null || radiusMeters === null) {
      return;
    }
    this.save.emit({ ...rest, location, radiusMeters });
  }
}
