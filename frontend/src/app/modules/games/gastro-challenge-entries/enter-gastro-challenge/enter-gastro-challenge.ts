import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SaveEntryDto } from '../../api/games-api-types';
import {
  ChallengeEntryForm,
  createChallengeEntryForm,
} from '../challenge-entry-form/challenge-entry-form';
import { GastroChallengeEntries } from '../gastro-challenge-entries';

@Component({
  imports: [ChallengeEntryForm, RouterLink],
  selector: 'app-enter-gastro-challenge',
  styleUrl: './enter-gastro-challenge.scss',
  templateUrl: './enter-gastro-challenge.html',
})
export class EnterGastroChallenge {
  private readonly gastroChallengeEntries = inject(GastroChallengeEntries);
  private readonly router = inject(Router);

  // The challenge's id, from the route.
  readonly id = input.required<string>();

  protected readonly fields = createChallengeEntryForm();
  protected readonly uploadImage = (file: File) => this.gastroChallengeEntries.uploadImage(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async enter(dto: SaveEntryDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.gastroChallengeEntries.enter(this.id(), dto);
      await this.router.navigate(['/games/gastro-challenges', this.id()]);
    } catch (failure) {
      // Without a server message the entry may have been saved.
      this.error.set(
        serverMessage(failure, 'Prijava nije potvrđena. Pre novog pokušaja proveri stranicu izazova.'),
      );
    } finally {
      this.pending.set(false);
    }
  }
}
