import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { MyEntryDto, SaveEntryDto } from '../../api/games-api-types';
import {
  ChallengeEntryForm,
  createChallengeEntryForm,
} from '../challenge-entry-form/challenge-entry-form';
import { GastroChallengeEntries } from '../gastro-challenge-entries';

@Component({
  imports: [ChallengeEntryForm, RouterLink],
  selector: 'app-edit-challenge-entry',
  styleUrl: './edit-challenge-entry.scss',
  templateUrl: './edit-challenge-entry.html',
})
export class EditChallengeEntry {
  private readonly gastroChallengeEntries = inject(GastroChallengeEntries);
  private readonly router = inject(Router);

  // The challenge's id, from the route.
  readonly id = input.required<string>();

  protected readonly myEntry = httpResource<MyEntryDto>(
    () => `/api/games/gastro-challenges/${this.id()}/entries/mine`,
  );

  // Null when the owner has no entry in this challenge.
  protected readonly entry = computed(() =>
    this.myEntry.hasValue() ? this.myEntry.value().entry : null,
  );

  protected readonly fields = createChallengeEntryForm(() => this.entry());
  protected readonly uploadImage = (file: File) => this.gastroChallengeEntries.uploadImage(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async change(dto: SaveEntryDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.gastroChallengeEntries.change(this.id(), dto);
      await this.router.navigate(['/games/gastro-challenges', this.id()]);
    } catch (failure) {
      // Without a server message the change may have been saved.
      this.error.set(
        serverMessage(failure, 'Izmena nije potvrđena. Pre novog pokušaja proveri stranicu izazova.'),
      );
    } finally {
      this.pending.set(false);
    }
  }
}
