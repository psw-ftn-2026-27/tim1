import { DatePipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { SocialChallengeParticipationDto } from '../../api/games-api-types';
import { SocialChallengeParticipation } from '../social-challenge-participation';

@Component({
  selector: 'app-play-social-challenge',
  imports: [DatePipe, Map, RouterLink],
  templateUrl: './play-social-challenge.html',
  styleUrl: './play-social-challenge.scss',
})
export class PlaySocialChallenge {
  private readonly participation = inject(SocialChallengeParticipation);
  private checking = false;

  readonly id = input.required<string>();

  protected readonly activating = signal(false);
  protected readonly savingPosition = signal(false);
  protected readonly positionMessage = signal<string | null>(null);
  protected readonly positionError = signal<string | null>(null);
  protected readonly activationError = signal<string | null>(null);
  protected readonly presenceError = signal<string | null>(null);
  protected readonly details = httpResource<SocialChallengeParticipationDto>(
    () => `/api/games/play/social-challenges/${this.id()}`,
  );
  private readonly activeExecutionId = computed(() => {
    if (!this.details.hasValue()) {
      return null;
    }

    const state = this.details.value();
    return state.status === 'Participating' ? state.executionId : null;
  });
  private readonly latitude = computed(() => this.details.hasValue() ? this.details.value().latitude : null);
  private readonly longitude = computed(() => this.details.hasValue() ? this.details.value().longitude : null);
  protected readonly challengePins = computed<readonly MapPin[]>(() => {
    const latitude = this.latitude();
    const longitude = this.longitude();
    return latitude === null || longitude === null ? [] : [{ latitude, longitude }];
  });

  constructor() {
    // One timer follows the active execution and stops when the page or execution changes.
    effect((onCleanup) => {
      const challengeId = this.id();
      const executionId = this.activeExecutionId();
      if (!executionId) {
        return;
      }

      let watching = true;
      const check = () => void this.checkPresence(challengeId, executionId, () => watching);
      check();
      const timer = window.setInterval(check, 10_000);
      onCleanup(() => {
        watching = false;
        window.clearInterval(timer);
      });
    });
  }

  protected remainingParticipants(state: SocialChallengeParticipationDto): number {
    return Math.max(0, (state.requiredParticipants ?? 0) - state.activeParticipants);
  }

  protected async savePosition(position: MapPin): Promise<void> {
    if (this.savingPosition() || this.activating()) {
      return;
    }

    this.savingPosition.set(true);
    this.positionMessage.set(null);
    this.positionError.set(null);
    let saved = false;
    try {
      await this.participation.savePosition(position);
      this.positionMessage.set('Position saved.');
      this.activationError.set(null);
      saved = true;
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    } finally {
      this.savingPosition.set(false);
    }

    const challengeId = this.id();
    const executionId = this.activeExecutionId();
    if (saved && executionId) {
      await this.checkPresence(challengeId, executionId, () => this.id() === challengeId);
    }
  }

  protected async activate(): Promise<void> {
    if (this.activating() || this.savingPosition() || this.details.isLoading()) {
      return;
    }

    this.activating.set(true);
    this.activationError.set(null);
    try {
      await this.participation.activate(this.id());
    } catch (failure) {
      this.activationError.set(serverMessage(failure, 'Could not activate this social challenge.'));
    } finally {
      this.details.reload();
      this.activating.set(false);
    }
  }

  private async checkPresence(
    challengeId: string,
    executionId: string,
    isWatching: () => boolean,
  ): Promise<void> {
    if (this.checking) {
      return;
    }

    this.checking = true;
    try {
      await this.participation.checkPresence(challengeId, executionId);
      if (isWatching()) {
        this.presenceError.set(null);
      }
    } catch {
      if (isWatching()) {
        this.presenceError.set('Could not check your presence. We will try again.');
      }
    } finally {
      this.checking = false;
      if (isWatching()) {
        this.details.reload();
      }
    }
  }
}
