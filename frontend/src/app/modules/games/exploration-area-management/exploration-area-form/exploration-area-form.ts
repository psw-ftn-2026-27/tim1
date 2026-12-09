import { Component, computed, input, output, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { SaveExplorationAreaDto } from '../../api/games-api-types';

// The radius is null while its input is empty, and the center is null until it is placed on the map.
export function createExplorationAreaForm() {
  return form(
    signal({
      name: '',
      description: '',
      radiusMeters: null as number | null,
      center: null as MapPin | null,
    }),
    (path) => {
      required(path.name, { message: 'Name is required.' });
      required(path.description, { message: 'Description is required.' });
      required(path.radiusMeters, { message: 'Enter the radius in meters.' });
      min(path.radiusMeters, 300, { message: 'The radius must be at least 300 m.' });
      max(path.radiusMeters, 3000, { message: 'The radius can be at most 3000 m.' });
      required(path.center, { message: 'Click the map to place the center.' });
    },
  );
}

@Component({
  selector: 'app-exploration-area-form',
  imports: [FormField, Map],
  templateUrl: './exploration-area-form.html',
  styleUrl: './exploration-area-form.scss',
})
export class ExplorationAreaForm {
  readonly fields = input.required<ReturnType<typeof createExplorationAreaForm>>();
  readonly pending = input(false);
  readonly saveLabel = input.required<string>();
  readonly showCancel = input(false);
  readonly save = output<SaveExplorationAreaDto>();
  readonly cancelled = output<void>();

  // The shared map cannot draw a circle yet, so it shows the area's center as its only pin.
  protected readonly pins = computed<MapPin[]>(() => {
    const center = this.fields().center().value();
    return center === null ? [] : [center];
  });

  protected placeCenter(pin: MapPin): void {
    this.fields().center().value.set(pin);
  }

  protected coordinates(pin: MapPin): string {
    return `${pin.latitude.toFixed(5)}, ${pin.longitude.toFixed(5)}`;
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const state = this.fields()();
    if (this.pending() || !state.valid()) {
      return;
    }

    // The form is valid, so the radius and the center are set.
    const { name, description, radiusMeters, center } = state.value();
    this.save.emit({ name, description, radiusMeters: radiusMeters!, center: center! });
  }
}
