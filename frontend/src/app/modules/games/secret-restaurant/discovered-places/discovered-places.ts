import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin, type MapRouteRequest } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { DiscoveredPlaceDto, DiscoveredPlacesDto } from '../../api/games-api-types';
import { SocialChallengeParticipation } from '../../social-challenge-participation/social-challenge-participation';
import { SecretRestaurant } from '../secret-restaurant';

// The last step of the photo, which is open once the round is finished.
const WHOLE_PHOTO_STEP = 5;

@Component({
  imports: [Map, ProtectedImage, RouterLink],
  selector: 'app-discovered-places',
  styleUrl: './discovered-places.scss',
  templateUrl: './discovered-places.html',
})
export class DiscoveredPlaces {
  private readonly secretRestaurant = inject(SecretRestaurant);
  private readonly positioning = inject(SocialChallengeParticipation);

  protected readonly discovered = httpResource<DiscoveredPlacesDto>(
    () => '/api/games/secret-restaurant/discovered',
  );

  // The round whose place the player is walking to.
  private readonly targetRoundId = signal<string | null>(null);
  // The position set on this page; before that, the one saved earlier.
  private readonly newPosition = signal<MapPin | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly collected = signal<string | null>(null);

  protected readonly places = computed(() =>
    this.discovered.hasValue() ? this.discovered.value().places : [],
  );
  protected readonly target = computed(
    () => this.places().find((place) => place.roundId === this.targetRoundId()) ?? null,
  );
  protected readonly position = computed<MapPin | null>(
    () =>
      this.newPosition() ?? (this.discovered.hasValue() ? this.discovered.value().position : null),
  );
  protected readonly pins = computed<MapPin[]>(() => {
    const locations = [this.target()?.location ?? null, this.position()];
    return locations.filter((location) => location !== null);
  });
  protected readonly route = computed<MapRouteRequest | null>(() => {
    const target = this.target();
    const position = this.position();
    return target && position ? { points: [position, target.location], mode: 'Walking' } : null;
  });

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('sr-Latn-RS', { dateStyle: 'medium' });
  }

  protected photoUrl(place: DiscoveredPlaceDto): string {
    return `/api/games/secret-restaurant/rounds/${place.roundId}/photo/${WHOLE_PHOTO_STEP}`;
  }

  protected canVisit(place: DiscoveredPlaceDto): boolean {
    return place.arrivedAt === null && new Date(place.visitUntil) > new Date();
  }

  protected async showDirections(place: DiscoveredPlaceDto): Promise<void> {
    this.targetRoundId.set(place.roundId);
    this.collected.set(null);
    await this.run(
      () => this.secretRestaurant.requestDirections(place.roundId),
      'Zahtev za rutu nije zabeležen, ali ruta radi.',
    );
  }

  protected async setPosition(position: MapPin): Promise<void> {
    await this.run(async () => {
      await this.positioning.savePosition(position);
      this.newPosition.set(position);
    }, 'Poziciju nije moguće sačuvati.');
  }

  protected async arrive(place: DiscoveredPlaceDto): Promise<void> {
    await this.run(
      async () => {
        await this.secretRestaurant.arrive(place.roundId);
        this.collected.set(place.name);
        this.targetRoundId.set(null);
        this.discovered.reload();
      },
      'Dolazak nije sačuvan. Pokušaj ponovo.',
      'Još nisi na mestu. Postavi poziciju na najviše 50 m od njega, pa pokušaj ponovo.',
    );
  }

  // The refusal message is for a request the server understood but did not allow.
  private async run(
    command: () => Promise<void>,
    failureMessage: string,
    refusalMessage = failureMessage,
  ): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
    } catch (failure) {
      const refused = failure instanceof HttpErrorResponse && failure.status === 400;
      this.error.set(refused ? refusalMessage : failureMessage);
    } finally {
      this.pending.set(false);
    }
  }
}
