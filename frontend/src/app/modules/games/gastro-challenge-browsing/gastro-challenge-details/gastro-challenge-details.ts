import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  GastroChallengeDto,
  GastroChallengeEntryDto,
  MyEntryDto,
  MyTastingsDto,
} from '../../api/games-api-types';
import { ChallengeEntryCard } from '../challenge-entry-card/challenge-entry-card';
import { GastroChallengeBrowsing } from '../gastro-challenge-browsing';
import { MyEntry } from '../my-entry/my-entry';

@Component({
  imports: [ChallengeEntryCard, Map, MyEntry, RouterLink],
  selector: 'app-gastro-challenge-details',
  styleUrl: './gastro-challenge-details.scss',
  templateUrl: './gastro-challenge-details.html',
})
export class GastroChallengeDetails {
  private readonly auth = inject(Auth);
  private readonly gastroChallengeBrowsing = inject(GastroChallengeBrowsing);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly isVenue = computed(
    () => this.auth.user()?.roles.includes('venue') ?? false,
  );

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly challenge = httpResource<GastroChallengeDto>(
    () => `/api/games/gastro-challenges/${this.id()}`,
  );

  protected readonly entries = httpResource<GastroChallengeEntryDto[]>(
    () => `/api/games/gastro-challenges/${this.id()}/entries`,
  );

  // Only a venue owner has an entry of their own; for the other roles nothing is requested.
  protected readonly myEntry = httpResource<MyEntryDto>(() =>
    this.isVenue() ? `/api/games/gastro-challenges/${this.id()}/entries/mine` : undefined,
  );

  // Only an explorer has tastings; for the other roles nothing is requested.
  protected readonly myTastings = httpResource<MyTastingsDto>(() =>
    this.isExplorer() ? `/api/games/gastro-challenges/${this.id()}/tastings/mine` : undefined,
  );

  protected readonly notFound = computed(() => {
    const failure = this.challenge.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  // The shared map cannot draw a circle yet, so the area is shown by a pin at its center.
  protected readonly pins = computed<MapPin[]>(() => {
    const center = this.challenge.hasValue() ? [this.challenge.value().center] : [];
    const venues = this.entries.hasValue()
      ? this.entries.value().map((entry) => entry.venueLocation)
      : [];
    const position = this.position();
    return [...center, ...venues, ...(position ? [position] : [])];
  });

  // The simulated position of the explorer, set by clicking the map. It is not kept between pages.
  protected readonly position = signal<MapPin | null>(null);

  protected readonly canTaste = computed(
    () => this.isExplorer() && this.challenge.hasValue() && this.challenge.value().isOngoing,
  );

  protected readonly tastings = computed(() =>
    this.myTastings.hasValue() ? this.myTastings.value() : null,
  );

  // While a comparison waits, the ranking is not offered, so that it does not influence the choice.
  // An explorer who can still taste sees the link only once it is known that no comparison waits.
  protected readonly canSeeRanking = computed(
    () => !this.canTaste() || this.tastings()?.hasPendingComparison === false,
  );

  // The entry whose tasting is being recorded. Meanwhile no other tasting can be recorded.
  protected readonly recordingEntryId = signal<string | null>(null);
  protected readonly tastingError = signal<{ entryId: string; message: string } | null>(null);
  protected readonly firstTastingRecorded = signal(false);

  protected readonly tastingDisabled = computed(
    () =>
      this.position() === null ||
      this.recordingEntryId() !== null ||
      this.myTastings.isLoading() ||
      this.tastings()?.hasPendingComparison === true,
  );

  // Null when the next tasting is already possible. Rounded up to a whole minute, so that the
  // tasting is really possible at the time shown.
  protected readonly nextTastingTime = computed(() => {
    const nextTastingAt = this.tastings()?.nextTastingAt ?? null;
    if (nextTastingAt === null || new Date(nextTastingAt) <= new Date()) {
      return null;
    }

    const minute = 60_000;
    const rounded = new Date(Math.ceil(new Date(nextTastingAt).getTime() / minute) * minute);
    return rounded.toLocaleTimeString('sr-Latn-RS', { hour: '2-digit', minute: '2-digit' });
  });

  // True while the question about withdrawing replaces the buttons of the entry.
  protected readonly confirmingWithdrawal = signal(false);
  protected readonly pending = signal(false);
  protected readonly withdrawError = signal<string | null>(null);

  protected confirmWithdrawal(confirming: boolean): void {
    this.withdrawError.set(null);
    this.confirmingWithdrawal.set(confirming);
  }

  protected async withdraw(): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.withdrawError.set(null);
    try {
      await this.gastroChallengeBrowsing.withdrawEntry(this.id());
      this.myEntry.reload();
      this.entries.reload();
    } catch (failure) {
      this.withdrawError.set(
        serverMessage(failure, 'Odjava nije potvrđena. Osveži stranicu i proveri svoju prijavu.'),
      );
    } finally {
      this.confirmingWithdrawal.set(false);
      this.pending.set(false);
    }
  }

  protected setPosition(position: MapPin): void {
    this.position.set(position);
    this.tastingError.set(null);
  }

  protected async recordTasting(entryId: string): Promise<void> {
    const position = this.position();
    if (position === null || this.tastingDisabled()) {
      return;
    }

    this.recordingEntryId.set(entryId);
    this.tastingError.set(null);
    this.firstTastingRecorded.set(false);
    try {
      const comparisonId = await this.gastroChallengeBrowsing.recordTasting(this.id(), {
        entryId,
        position,
      });
      if (comparisonId !== null) {
        await this.router.navigate(['/games/gastro-challenges', this.id(), 'comparison']);
        return;
      }
      this.firstTastingRecorded.set(true);
      this.myTastings.reload();
    } catch (failure) {
      // Without a server message the tasting may have been saved, so the page reads it again.
      this.tastingError.set({
        entryId,
        message: serverMessage(
          failure,
          'Proba nije potvrđena. Ako jelo nema oznaku „Probano“, pokušaj ponovo.',
        ),
      });
      this.myTastings.reload();
    } finally {
      this.recordingEntryId.set(null);
    }
  }

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
