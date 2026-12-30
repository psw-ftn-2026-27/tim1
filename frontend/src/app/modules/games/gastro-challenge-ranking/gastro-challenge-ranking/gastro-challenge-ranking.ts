import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DuelDto, GastroChallengeRankingDto } from '../../api/games-api-types';
import { formatResult, RankedEntry } from '../ranked-entry/ranked-entry';

@Component({
  imports: [RankedEntry, RouterLink],
  selector: 'app-gastro-challenge-ranking',
  styleUrl: './gastro-challenge-ranking.scss',
  templateUrl: './gastro-challenge-ranking.html',
})
export class GastroChallengeRanking {
  // The challenge's id, from the route.
  readonly id = input.required<string>();

  protected readonly ranking = httpResource<GastroChallengeRankingDto>(
    () => `/api/games/gastro-challenges/${this.id()}/ranking`,
  );

  protected readonly notFound = computed(() => {
    const failure = this.ranking.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly winners = computed(() =>
    this.ranking.hasValue() ? this.ranking.value().entries.filter((entry) => entry.isWinner) : [],
  );

  // The entry whose duels are shown. Only one can be open at a time.
  protected readonly openEntryId = signal<string | null>(null);

  // Nothing is requested until an entry is opened.
  protected readonly duels = httpResource<DuelDto[]>(() => {
    const entryId = this.openEntryId();
    return entryId === null
      ? undefined
      : `/api/games/gastro-challenges/${this.id()}/entries/${entryId}/duels`;
  });

  protected readonly formatResult = formatResult;

  protected toggleDuels(entryId: string): void {
    this.openEntryId.set(this.openEntryId() === entryId ? null : entryId);
  }

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
