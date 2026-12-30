import { Component, input } from '@angular/core';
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

  protected readonly formatAmount = formatAmount;
}
