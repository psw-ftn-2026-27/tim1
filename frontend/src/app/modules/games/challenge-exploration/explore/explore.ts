import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin, type MapRouteRequest } from '../../../../shared/ui/map/map';
import { formatDate } from '../../../../shared/util/format-date';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChallengeType,
  DiscoveredChallengeDto,
  ExplorationMapDto,
  LocationDto,
} from '../../api/games-api-types';
import { ChallengeExploration } from '../challenge-exploration';
import { Compass } from '../compass/compass';

const TYPE_NAMES: Record<ChallengeType, string> = {
  Quiz: 'Quiz',
  Social: 'Social challenge',
  Location: 'Location challenge',
  Quest: 'Quest',
  SecretRestaurant: 'Secret restaurant',
};

@Component({
  imports: [Compass, Map, RouterLink],
  selector: 'app-explore',
  styleUrl: './explore.scss',
  templateUrl: './explore.html',
})
export class Explore {
  private readonly challengeExploration = inject(ChallengeExploration);

  protected readonly exploration = httpResource<ExplorationMapDto>(() => '/api/games/exploration/map');

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly selectedId = signal<string | null>(null);
  protected readonly routeLengthKm = signal<number | null>(null);

  // The player's position and every discovered challenge. The shared map draws all pins alike,
  // so the list next to it says what each one is.
  protected readonly pins = computed<MapPin[]>(() => {
    if (!this.exploration.hasValue()) {
      return [];
    }
    const { position, challenges } = this.exploration.value();
    const challengePins = challenges.map((challenge) => challenge.location);
    return position === null ? challengePins : [position, ...challengePins];
  });

  protected readonly selected = computed<DiscoveredChallengeDto | null>(() => {
    if (!this.exploration.hasValue()) {
      return null;
    }
    const id = this.selectedId();
    return this.exploration.value().challenges.find((challenge) => challenge.id === id) ?? null;
  });

  // A walking route from the player to the selected challenge, drawn by the shared map.
  protected readonly routeRequest = computed<MapRouteRequest | null>(() => {
    const position = this.exploration.hasValue() ? this.exploration.value().position : null;
    const challenge = this.selected();
    return position === null || challenge === null
      ? null
      : { points: [position, challenge.location], mode: 'Walking' };
  });

  protected readonly formatDate = formatDate;

  protected typeName(type: ChallengeType): string {
    return TYPE_NAMES[type];
  }

  protected coordinates(location: LocationDto): string {
    return `${location.latitude.toFixed(5)}, ${location.longitude.toFixed(5)}`;
  }

  protected distance(meters: number): string {
    return meters < 1000 ? `${Math.round(meters)} m` : `${(meters / 1000).toFixed(1)} km`;
  }

  // Where the player activates a challenge they stand next to.
  protected playLink(challenge: DiscoveredChallengeDto): string[] {
    switch (challenge.type) {
      case 'Quiz':
        return ['/games/play/quizzes', challenge.id];
      case 'Social':
        return ['/games/play/social-challenges', challenge.id];
      case 'Location':
        return ['/games/location-challenges/nearby'];
      case 'Quest':
      case 'SecretRestaurant':
        // These never stand on the exploration map; the cases only complete the switch.
        return ['/games'];
    }
  }

  protected select(challengeId: string): void {
    this.selectedId.set(this.selectedId() === challengeId ? null : challengeId);
  }

  // A click on the map moves the player there; the reloaded map shows what they discovered.
  protected async savePosition(pin: MapPin): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.challengeExploration.savePosition({
        latitude: pin.latitude,
        longitude: pin.longitude,
      });
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save your position.'));
    } finally {
      this.pending.set(false);
      this.exploration.reload();
    }
  }
}
