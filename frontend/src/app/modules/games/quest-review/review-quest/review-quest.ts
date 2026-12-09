import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { QuestReviewDetailDto } from '../../api/games-api-types';
import { questStatusLabel } from '../../quest-management/quest-management';
import { QuestReview } from '../quest-review';
import { QuestReviewContent } from '../quest-review-content/quest-review-content';

type ReviewDecision = 'publish' | 'return';

@Component({
  selector: 'app-review-quest',
  imports: [DatePipe, FormField, RouterLink, QuestReviewContent],
  templateUrl: './review-quest.html',
  styleUrl: './review-quest.scss',
})
export class ReviewQuest {
  private readonly review = inject(QuestReview);
  readonly id = input.required<string>();

  private readonly resourceUrl = computed(() => '/api/games/quests/review/' + this.id());
  protected readonly quest = httpResource<QuestReviewDetailDto>(() => this.resourceUrl());
  protected readonly photoBaseUrl = computed(() => this.resourceUrl() + '/photos');
  protected readonly statusLabel = questStatusLabel;
  protected readonly decision = signal<ReviewDecision | null>(null);
  protected readonly pending = signal(false);
  protected readonly success = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly unavailable = computed(() => {
    const error = this.quest.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  private readonly canDecide = computed(
    () =>
      this.quest.hasValue() &&
      this.quest.value().status === 'SubmittedForReview' &&
      this.success() === null,
  );
  protected readonly showsDecision = computed(
    () =>
      this.canDecide() ||
      (this.decision() !== null &&
        this.success() !== null &&
        (this.quest.isLoading() || !this.quest.hasValue())),
  );
  protected readonly busy = computed(
    () => this.pending() || this.quest.isLoading() || this.success() !== null,
  );
  protected readonly returnForm = form(signal({ reason: '' }), (path) => {
    required(path.reason, { message: 'Unesi obrazloženje.' });
    validate(path.reason, ({ value }) =>
      value() && !value().trim() ? { kind: 'blank', message: 'Unesi obrazloženje.' } : null,
    );
  });

  protected choose(decision: ReviewDecision): void {
    if (this.busy() || !this.canDecide()) return;
    this.error.set(null);
    this.decision.set(decision);
  }

  protected cancel(): void {
    if (this.pending()) return;
    this.error.set(null);
    this.decision.set(null);
    this.returnForm().reset({ reason: '' });
  }

  protected async publish(): Promise<void> {
    await this.decide(
      'publish',
      () => this.review.publish(this.id()),
      'Potraga je objavljena.',
      'Potragu nije moguće objaviti.',
    );
  }

  protected async returnForRevision(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.returnForm().valid()) return;

    const reason = this.returnForm.reason().value().trim();
    await this.decide(
      'return',
      () => this.review.returnForRevision(this.id(), { reason }),
      'Potraga je vraćena na doradu.',
      'Potragu nije moguće vratiti na doradu.',
    );
  }

  private async decide(
    decision: ReviewDecision,
    command: () => Promise<void>,
    success: string,
    fallback: string,
  ): Promise<void> {
    if (this.busy() || !this.canDecide() || this.decision() !== decision) return;

    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
      this.success.set(success);
      this.quest.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
    }
  }
}
