import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { NearbyLocationChallengesDto } from '../../api/games-api-types';
import { type MapPin } from '../../../../shared/ui/map/map';
import { PlayerPositionMap } from '../../social-challenge-participation/player-position-map/player-position-map';
import { SocialChallengeParticipation } from '../../social-challenge-participation/social-challenge-participation';
import { LocationChallengeSolving } from '../location-challenge-solving';

@Component({
  imports: [PlayerPositionMap, RouterLink],
  selector: 'app-nearby-location-challenges',
  styleUrl: './nearby-location-challenges.scss',
  templateUrl: './nearby-location-challenges.html',
})
export class NearbyLocationChallenges {
  private readonly positioning = inject(SocialChallengeParticipation);
  protected readonly savePosition = (position: MapPin): Promise<void> =>
    this.positioning.savePosition(position);
  protected readonly savingPosition = signal(false);

  private readonly locationChallengeSolving = inject(LocationChallengeSolving);
  private readonly router = inject(Router);

 protected readonly nearby = httpResource<NearbyLocationChallengesDto>(
    () => '/api/games/location-challenges/nearby',
  );

  protected readonly activatingId = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);



  protected distance(meters: number): string {
    return meters < 1000 ? `${Math.round(meters)} m` : `${(meters / 1000).toFixed(1)} km`;
  }

  protected async activate(challengeId: string): Promise<void> {
    if (this.activatingId() !== null || this.savingPosition() || this.nearby.isLoading()) return;
    this.error.set(null);
    try {
      await this.locationChallengeSolving.activate(challengeId);
      await this.router.navigate(['/games/location-challenges', challengeId, 'attempt']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not activate the challenge.'));
      this.nearby.reload();
    } finally {
      this.activatingId.set(null);
    }
  }
}
