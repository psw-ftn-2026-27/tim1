import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { GastroChallengeDto, GastroChallengeEntryDto, MyEntryDto } from '../../api/games-api-types';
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

  readonly id = input.required<string>();

  protected readonly isVenue = computed(
    () => this.auth.user()?.roles.includes('venue') ?? false,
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
    return [...center, ...venues];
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

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
