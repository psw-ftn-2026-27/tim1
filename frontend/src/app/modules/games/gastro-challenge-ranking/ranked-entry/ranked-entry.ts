import { Component, computed, input } from '@angular/core';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { RankedEntryDto } from '../../api/games-api-types';

// The result with the right Serbian forms of the nouns, for example "4 pobede, 1 poraz".
export function formatResult(wins: number, losses: number): string {
  const winsWord = isFew(wins) ? 'pobede' : 'pobeda';
  const lossesWord = isOne(losses) ? 'poraz' : 'poraza';
  return `${wins} ${winsWord}, ${losses} ${lossesWord}`;
}

// 1, 21, 31… but not 11.
function isOne(count: number): boolean {
  return count % 10 === 1 && count % 100 !== 11;
}

// 2, 3, 4, 22, 23, 24… but not 12, 13, 14.
function isFew(count: number): boolean {
  const lastDigit = count % 10;
  const lastTwoDigits = count % 100;
  return lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14);
}

// The content of one row of the ranking. The page decides whether the row can be opened.
@Component({
  imports: [ProtectedImage],
  selector: 'app-ranked-entry',
  styleUrl: './ranked-entry.scss',
  templateUrl: './ranked-entry.html',
})
export class RankedEntry {
  readonly challengeId = input.required<string>();
  readonly entry = input.required<RankedEntryDto>();
  // How many different explorers an entry needs to be able to win.
  readonly minExplorers = input.required<number>();

  // Null when the entry has no finished comparison.
  protected readonly winPercentage = computed(
    () =>
      this.entry().winPercentage?.toLocaleString('sr-Latn-RS', { maximumFractionDigits: 1 }) ??
      null,
  );

  protected readonly result = computed(() => formatResult(this.entry().wins, this.entry().losses));

  protected readonly explorers = computed(() => {
    const count = this.entry().explorerCount;
    return count < this.minExplorers()
      ? `${count} od ${this.minExplorers()} turista`
      : `${count} ${isFew(count) ? 'turiste' : 'turista'}`;
  });
}
