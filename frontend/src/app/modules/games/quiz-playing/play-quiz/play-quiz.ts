import { httpResource } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { QuizPlayStateDto } from '../../api/games-api-types';
import { PlayerPositionMap } from '../../social-challenge-participation/player-position-map/player-position-map';
import { SocialChallengeParticipation } from '../../social-challenge-participation/social-challenge-participation';
import { QuizActivation } from '../quiz-activation/quiz-activation';
import { QuizPlaying } from '../quiz-playing';
import { QuizQuestion } from '../quiz-question/quiz-question';
import { QuizResult } from '../quiz-result/quiz-result';

@Component({
  selector: 'app-play-quiz',
  imports: [PlayerPositionMap, QuizActivation, QuizQuestion, QuizResult, RouterLink],
  templateUrl: './play-quiz.html',
  styleUrl: './play-quiz.scss',
})
export class PlayQuiz {
  private readonly playing = inject(QuizPlaying);
  private readonly positioning = inject(SocialChallengeParticipation);
  protected readonly savePosition = (position: MapPin): Promise<void> =>
    this.positioning.savePosition(position);
  protected readonly savingPosition = signal(false);

  readonly id = input.required<string>();

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // Set only after this page's own successful answer, so a reopened page starts at the question.
  protected readonly showFeedback = signal(false);
  protected readonly quiz = httpResource<QuizPlayStateDto>(
    () => `/api/games/play/quizzes/${this.id()}`,
  );

  // Questions answered so far: the current question is not answered yet.
  protected answeredCount(state: QuizPlayStateDto): number {
    return Math.max(0, (state.questionNumber ?? 1) - 1);
  }

  // How far through the quiz the player is, for the progress bar.
  protected percentAnswered(state: QuizPlayStateDto): number {
    const count = state.questionCount ?? 0;
    return count === 0 ? 0 : (this.answeredCount(state) / count) * 100;
  }

  protected async activate(position: MapPin): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await this.playing.activate(this.id(), position);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not activate the quiz.'));
    } finally {
      this.quiz.reload();
      this.pending.set(false);
    }
  }

  protected async answer(questionId: string, answerIndex: number): Promise<void> {
    if (this.pending() || this.savingPosition()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await this.playing.answer(this.id(), { questionId, answerIndex });
      this.showFeedback.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the answer.'));
    } finally {
      this.quiz.reload();
      this.pending.set(false);
    }
  }
}
