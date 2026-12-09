import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import { LocationChallengeAttemptDto } from '../../api/games-api-types';
import { Compass } from '../../challenge-exploration/compass/compass';
import { PlayerPositionMap } from '../../social-challenge-participation/player-position-map/player-position-map';
import { SocialChallengeParticipation } from '../../social-challenge-participation/social-challenge-participation';
import { LocationChallengeSolving } from '../location-challenge-solving';

@Component({
  imports: [Compass, Map, PlayerPositionMap, ProtectedImage, RouterLink],
  selector: 'app-location-challenge-attempt',
  styleUrl: './location-challenge-attempt.scss',
  templateUrl: './location-challenge-attempt.html',
})
export class LocationChallengeAttempt {
  private readonly positioning = inject(SocialChallengeParticipation);
  protected readonly savePosition = (position: MapPin): Promise<void> =>
    this.positioning.savePosition(position);
  protected readonly savingPosition = signal(false);

  private readonly locationChallengeSolving = inject(LocationChallengeSolving);

  readonly id = input.required<string>();

  protected readonly attempt = httpResource<LocationChallengeAttemptDto>(
    () => `/api/games/location-challenges/${this.id()}/attempt`,
  );

  protected readonly checking = signal(false);
  protected readonly error = signal<string | null>(null);

  // The shared map cannot draw a circle yet, so it shows the circle's center as a pin and
  // the page states the diameter.
  protected readonly centerPins = computed<MapPin[]>(() =>
    this.attempt.hasValue() ? [this.attempt.value().circle.center] : [],
  );

  protected imageUrl(imageId: string): string {
    return `/api/games/location-challenges/${this.id()}/attempt/images/${imageId}`;
  }

  protected diameter(meters: number): string {
    return meters < 1000 ? `${Math.round(meters)} m` : `${(meters / 1000).toFixed(1)} km`;
  }

  protected async checkLocation(): Promise<void> {
    if (this.checking() || this.savingPosition()) return;
    this.error.set(null);
    try {
      await this.locationChallengeSolving.checkLocation(this.id());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not check your location.'));
    } finally {
      this.checking.set(false);
      this.attempt.reload();
    }
  }
}
