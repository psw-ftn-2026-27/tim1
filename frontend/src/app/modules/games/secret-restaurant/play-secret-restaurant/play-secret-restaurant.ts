import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { SecretRestaurantDto } from '../../api/games-api-types';
import { DistanceRing } from '../distance-ring/distance-ring';
import { GuessHistory, type GuessRow } from '../guess-history/guess-history';
import { KITCHEN_KIND_NAMES, PlacePicker } from '../place-picker/place-picker';
import { SecretRestaurant } from '../secret-restaurant';

@Component({
  imports: [DistanceRing, GuessHistory, Map, PlacePicker, ProtectedImage, RouterLink],
  selector: 'app-play-secret-restaurant',
  styleUrl: './play-secret-restaurant.scss',
  templateUrl: './play-secret-restaurant.html',
})
export class PlaySecretRestaurant {
  private readonly secretRestaurant = inject(SecretRestaurant);

  protected readonly today = httpResource<SecretRestaurantDto>(
    () => '/api/games/secret-restaurant/today',
  );

  protected readonly selectedId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly kindNames = KITCHEN_KIND_NAMES;
  protected readonly steps = [1, 2, 3, 4, 5];

  protected readonly places = computed(() =>
    this.today.hasValue() ? this.today.value().places : [],
  );
  protected readonly round = computed(() =>
    this.today.hasValue() ? this.today.value().round : null,
  );

  // The step is part of the address, so every miss loads a more open photo.
  protected readonly photoUrl = computed(() => {
    const round = this.round();
    return round === null
      ? ''
      : `/api/games/secret-restaurant/rounds/${round.id}/photo/${round.photoStep}`;
  });

  protected readonly guessRows = computed<GuessRow[]>(() =>
    (this.round()?.guesses ?? []).flatMap((guess) => {
      const place = this.places().find((candidate) => candidate.id === guess.foodPlaceId);
      return place ? [{ guess, place }] : [];
    }),
  );
  protected readonly triedIds = computed(() => this.guessRows().map((row) => row.place.id));

  // The newest miss that also says how far the secret is; there is none before the third.
  protected readonly lastDistance = computed(() => {
    const last = this.guessRows().at(-1);
    return last && last.guess.ring !== null ? { center: last.place, ring: last.guess.ring } : null;
  });

  protected readonly selected = computed(
    () => this.places().find((place) => place.id === this.selectedId()) ?? null,
  );

  // The map shows where the chosen place is, or every place until one is chosen.
  protected readonly pins = computed<MapPin[]>(() => {
    const selected = this.selected();
    return selected ? [selected.location] : this.places().map((place) => place.location);
  });

  protected readonly secretPins = computed<MapPin[]>(() => {
    const secret = this.round()?.secret;
    return secret ? [secret.location] : [];
  });

  protected async start(): Promise<void> {
    await this.run(
      () => this.secretRestaurant.start(),
      'Pogađanje nije moglo da počne. Pokušaj ponovo.',
    );
  }

  protected async guess(): Promise<void> {
    const foodPlaceId = this.selectedId();
    if (foodPlaceId === null) {
      return;
    }

    await this.run(
      () => this.secretRestaurant.guess({ foodPlaceId }),
      'Pokušaj nije sačuvan. Pokušaj ponovo.',
    );
    this.selectedId.set(null);
  }

  protected decimal(value: number): string {
    return value.toFixed(1).replace('.', ',');
  }

  private async run(command: () => Promise<void>, failureMessage: string): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
    } catch {
      this.error.set(failureMessage);
    } finally {
      this.pending.set(false);
      this.today.reload();
    }
  }
}
