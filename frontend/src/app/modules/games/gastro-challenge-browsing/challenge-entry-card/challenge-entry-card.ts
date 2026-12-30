import { Component, input, output } from '@angular/core';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { formatAmount } from '../../../../shared/util/format-amount';
import { GastroChallengeEntryDto } from '../../api/games-api-types';

@Component({
  imports: [ProtectedImage],
  selector: 'app-challenge-entry-card',
  styleUrl: './challenge-entry-card.scss',
  templateUrl: './challenge-entry-card.html',
})
export class ChallengeEntryCard {
  readonly challengeId = input.required<string>();
  readonly entry = input.required<GastroChallengeEntryDto>();
  // Only an explorer has tastings; for the other roles the card shows just the entry.
  readonly tasted = input(false);
  readonly canTaste = input(false);
  readonly tastingDisabled = input(false);
  // True while the tasting of this entry is being recorded.
  readonly recording = input(false);
  // Why the tasting of this entry was not recorded.
  readonly tastingError = input<string | null>(null);
  readonly taste = output<void>();

  protected readonly formatAmount = formatAmount;
}
