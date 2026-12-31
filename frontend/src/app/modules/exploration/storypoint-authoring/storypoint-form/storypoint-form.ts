import { Component, WritableSignal, computed, input, output } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Map, type MapPin, type MapPinKind } from '../../../../shared/ui/map/map';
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
  // The tour's storypoints without the edited one, shown pale and without circles, so the
  // edited one stands out.
  readonly otherStorypoints = input.required<StorypointDto[]>();
  // Edit only: the location the storypoint has on the server, which Reset location brings back.
  readonly savedLocation = input<CoordinateDto | null>(null);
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
  // no circle. It has no label, so a click on it still moves it a little; its name is in the form.
  protected readonly mapPins = computed<MapPin[]>(() => {
    const pins: MapPin[] = [
      ...this.keypoints().map((keypoint, index) => ({
        ...keypoint.location,
        kind: 'keypoint' as const,
        number: index + 1,
        label: keypoint.name,
      })),
      ...this.otherStorypoints().map((storypoint): MapPin => ({
        ...storypoint.location,
        kind: this.pinKind(storypoint.kind),
        number: this.keypointNumber(storypoint.keypointId),
        label: `${storypoint.name} · ${storypoint.kind === 'AtKeypoint' ? 'At the keypoint' : 'On the way to the keypoint'}`,
        emphasis: 'faded',
      })),
    ];
    const location = this.fields().location().value();
    if (location === null) {
      return pins;
    }
    const radius = this.fields().radiusMeters();
    const radiusMeters = radius.valid() ? radius.value() : null;
    const chosen: MapPin = {
      ...location,
      kind: this.pinKind(this.fields().kind().value()),
      emphasis: 'highlighted',
      number: this.keypointNumber(this.fields().keypointId().value()),
    };
    return [...pins, radiusMeters === null ? chosen : { ...chosen, radiusMeters }];
  });

  private pinKind(kind: StorypointKind): MapPinKind {
    return kind === 'AtKeypoint' ? 'storypoint' : 'way-storypoint';
  }

  // The number of the keypoint in the list and on the map; a storypoint pin shows it too.
  private keypointNumber(keypointId: string): number {
    return this.keypoints().findIndex((keypoint) => keypoint.id === keypointId) + 1;
  }

  protected readonly locationChanged = computed(() => {
    const saved = this.savedLocation();
    const chosen = this.fields().location().value();
    return saved?.latitude !== chosen?.latitude || saved?.longitude !== chosen?.longitude;
  });

  // Only the location goes back; the other fields keep what the author typed.
  protected resetLocation(): void {
    this.fields().location().value.set(this.savedLocation());
  }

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
