import { Component, input, output } from '@angular/core';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { QuestPlayLocationStepDto } from '../../api/games-api-types';

@Component({
  selector: 'app-quest-location-clue',
  imports: [ProtectedImage],
  templateUrl: './quest-location-clue.html',
  styleUrl: './quest-location-clue.scss',
})
export class QuestLocationClue {
  readonly step = input.required<QuestPlayLocationStepDto>();
  readonly photoUrl = input<string | null>(null);
  readonly disabled = input(false);
  readonly error = input<string | null>(null);
  readonly success = input<string | null>(null);
  readonly confirm = output<void>();
}
