import { DatePipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { QuestPlayLocationStepDto, QuestPlayStateDto } from '../../api/games-api-types';
import { PlayerPositionMap } from '../../social-challenge-participation/player-position-map/player-position-map';
import { SocialChallengeParticipation } from '../../social-challenge-participation/social-challenge-participation';
import { QuestLocationClue } from '../quest-location-clue/quest-location-clue';
import { QuestPlaying } from '../quest-playing';
import { QuestQuestion } from '../quest-question/quest-question';

const playUrl = '/api/games/quests/play';

@Component({
  selector: 'app-play-quest',
  imports: [DatePipe, PlayerPositionMap, QuestLocationClue, QuestQuestion, RouterLink],
  templateUrl: './play-quest.html',
  styleUrl: './play-quest.scss',
})
export class PlayQuest {
  private readonly positioning = inject(SocialChallengeParticipation);
  protected readonly savePosition = (position: MapPin): Promise<void> =>
    this.positioning.savePosition(position);
  protected readonly savingPosition = signal(false);
  protected readonly playerPosition = signal<MapPin | null>(null);

  private readonly playing = inject(QuestPlaying);
  readonly id = input.required<string>();

  protected readonly state = httpResource<QuestPlayStateDto>(() => playUrl + '/' + this.id());
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly confirmingAbandon = signal(false);
  protected readonly selected = signal<{ questionId: string; answerIndex: number } | null>(null);

  protected readonly disabled = computed(
    () => this.pending() || this.savingPosition() || this.state.isLoading() || !this.state.hasValue(),
  );
  protected readonly unavailable = computed(() => {
    const error = this.state.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  protected readonly startPins = computed<MapPin[]>(() => {
    if (!this.state.hasValue()) return [];
    const { latitude, longitude } = this.state.value().quest;
    return [{ latitude, longitude }];
  });

  protected selectedAnswer(questionId: string): number | null {
    const selected = this.selected();
    return selected?.questionId === questionId ? selected.answerIndex : null;
  }

  protected start(): Promise<void> {
    return this.run(
      () => this.playing.start(this.id()),
      'Potraga je započeta',
      'Potragu nije moguće započeti.',
    );
  }

  protected answer(attemptId: string, questionId: string): Promise<void> {
    const answerIndex = this.selectedAnswer(questionId);
    if (answerIndex === null) return Promise.resolve();

    return this.run(
      () => this.playing.submitQuizAnswer(attemptId, { questionId, answerIndex }),
      'Odgovor je sačuvan',
      'Odgovor nije moguće sačuvati.',
    );
  }

  protected confirmLocation(attemptId: string, stepId: string): Promise<void> {
    return this.run(
      () => this.playing.confirmLocation(attemptId, { stepId }),
      'Lokacija je potvrđena',
      'Lokaciju nije moguće potvrditi.',
    );
  }

  protected abandon(attemptId: string): Promise<void> {
    if (!this.confirmingAbandon()) return Promise.resolve();

    return this.run(
      () => this.playing.abandon(attemptId),
      'Napuštanje je zabeleženo',
      'Potragu trenutno nije moguće napustiti.',
    );
  }

  protected showAbandonConfirmation(): void {
    this.error.set(null);
    this.confirmingAbandon.set(true);
  }

  protected cancelAbandon(): void {
    this.error.set(null);
    this.confirmingAbandon.set(false);
  }

  protected photoUrl(attemptId: string, step: QuestPlayLocationStepDto): string | null {
    if (step.photoId === null) return null;
    return playUrl + '/attempts/' + attemptId + '/steps/' + step.id + '/photos/' + step.photoId;
  }

  private async run(
    command: () => Promise<unknown>,
    success: string,
    fallback: string,
  ): Promise<void> {
    if (this.disabled()) return;
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await command();
      this.success.set(success);
      this.selected.set(null);
      this.confirmingAbandon.set(false);
      this.state.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
    }
  }
}
