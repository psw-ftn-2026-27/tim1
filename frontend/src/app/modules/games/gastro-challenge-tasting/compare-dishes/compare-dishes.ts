import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import { ComparisonObstacle, PendingComparisonDto } from '../../api/games-api-types';
import { GastroChallengeTasting } from '../gastro-challenge-tasting';

// Why there is nothing to compare, shown in place of the dishes.
const obstacleMessages: Record<ComparisonObstacle, string> = {
  NothingPending: 'Nemaš poređenje koje čeka izbor.',
  Ended: 'Izazov je završen, pa poređenje više ne može da se završi.',
};

@Component({
  imports: [ProtectedImage, RouterLink],
  selector: 'app-compare-dishes',
  styleUrl: './compare-dishes.scss',
  templateUrl: './compare-dishes.html',
})
export class CompareDishes {
  private readonly gastroChallengeTasting = inject(GastroChallengeTasting);

  // The challenge's id, from the route.
  readonly id = input.required<string>();

  protected readonly comparison = httpResource<PendingComparisonDto>(
    () => `/api/games/gastro-challenges/${this.id()}/comparisons/pending`,
  );

  protected readonly obstacleMessage = computed(() => {
    const obstacle = this.comparison.hasValue() ? this.comparison.value().obstacle : null;
    return obstacle === null ? null : obstacleMessages[obstacle];
  });

  protected readonly selectedEntryId = signal<string | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // The comparison is not read again after the choice, because it no longer waits.
  protected readonly saved = signal(false);

  protected async confirm(): Promise<void> {
    const entryId = this.selectedEntryId();
    if (entryId === null || this.pending()) {
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      await this.gastroChallengeTasting.chooseBetterDish(this.id(), { entryId });
      this.saved.set(true);
    } catch (failure) {
      // Without a server message the choice may have been saved.
      this.error.set(serverMessage(failure, 'Izbor nije potvrđen. Osveži stranicu.'));
    } finally {
      this.pending.set(false);
    }
  }
}
