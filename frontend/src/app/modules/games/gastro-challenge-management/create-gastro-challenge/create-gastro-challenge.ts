import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { GastroChallengeManagement } from '../gastro-challenge-management';

@Component({
  imports: [FormField, Map, RouterLink],
  selector: 'app-create-gastro-challenge',
  styleUrl: './create-gastro-challenge.scss',
  templateUrl: './create-gastro-challenge.html',
})
export class CreateGastroChallenge {
  private readonly gastroChallengeManagement = inject(GastroChallengeManagement);
  private readonly router = inject(Router);

  // The end is local time, exactly as an <input type="datetime-local"> holds it.
  // The radius is null while its input is empty, and the center is null until it is placed on the map.
  protected readonly form = form(
    signal({
      name: '',
      dish: '',
      city: '',
      endsAt: '',
      radiusMeters: null as number | null,
      center: null as MapPin | null,
    }),
    (path) => {
      required(path.name, { message: 'Unesi naziv izazova.' });
      validate(path.name, ({ value }) =>
        value() && !value().trim() ? { kind: 'blank', message: 'Unesi naziv izazova.' } : null,
      );
      required(path.dish, { message: 'Unesi jelo.' });
      validate(path.dish, ({ value }) =>
        value() && !value().trim() ? { kind: 'blank', message: 'Unesi jelo.' } : null,
      );
      required(path.city, { message: 'Unesi grad.' });
      validate(path.city, ({ value }) =>
        value() && !value().trim() ? { kind: 'blank', message: 'Unesi grad.' } : null,
      );
      required(path.endsAt, { message: 'Unesi datum i vreme kraja.' });
      required(path.radiusMeters, { message: 'Unesi poluprečnik u metrima.' });
      min(path.radiusMeters, 500, { message: 'Poluprečnik mora da bude najmanje 500 m.' });
      max(path.radiusMeters, 15000, { message: 'Poluprečnik može da bude najviše 15000 m.' });
      validate(path.radiusMeters, ({ value }) =>
        value() !== null && !Number.isInteger(value())
          ? { kind: 'integer', message: 'Poluprečnik mora da bude ceo broj.' }
          : null,
      );
      required(path.center, { message: 'Klikni na mapu da postaviš centar područja.' });
    },
  );

  // The shared map cannot draw a circle yet, so it shows the area's center as its only pin.
  protected readonly pins = computed<MapPin[]>(() => {
    const center = this.form.center().value();
    return center === null ? [] : [center];
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected placeCenter(pin: MapPin): void {
    this.form.center().value.set(pin);
  }

  protected coordinates(pin: MapPin): string {
    return `${pin.latitude.toFixed(5)}, ${pin.longitude.toFixed(5)}`;
  }

  protected async publish(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending() || !this.form().valid()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      // The form is valid, so the radius and the center are set.
      const { name, dish, city, endsAt, radiusMeters, center } = this.form().value();
      const id = await this.gastroChallengeManagement.publish({
        name,
        dish,
        city,
        endsAt: new Date(endsAt).toISOString(),
        center: center!,
        radiusMeters: radiusMeters!,
      });
      await this.router.navigate(['/games/gastro-challenges', id]);
    } catch (failure) {
      // Without a server message the challenge may have been published, and it cannot be deleted.
      this.error.set(
        serverMessage(failure, 'Server nije potvrdio objavu. Pre novog pokušaja proveri spisak izazova.'),
      );
    } finally {
      this.pending.set(false);
    }
  }
}
