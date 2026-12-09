import { Component, input, output } from '@angular/core';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { QuestLocationStepDto } from '../../api/games-api-types';

@Component({
  selector: 'app-quest-step-list',
  imports: [ProtectedImage],
  templateUrl: './quest-step-list.html',
  styleUrl: './quest-step-list.scss',
})
export class QuestStepList {
  readonly steps = input.required<QuestLocationStepDto[]>();
  readonly editing = input.required<string | null>();
  readonly selectedStep = input.required<QuestLocationStepDto | null>();
  readonly editable = input.required<boolean>();
  readonly pending = input.required<boolean>();
  readonly error = input.required<string | null>();
  readonly photoBaseUrl = input.required<string>();

  readonly edit = output<QuestLocationStepDto | null>();
  readonly confirmRemoval = output<QuestLocationStepDto>();
  readonly remove = output<QuestLocationStepDto>();
  readonly arrange = output<void>();
  readonly moveUp = output<number>();
  readonly moveDown = output<number>();
  readonly saveOrder = output<void>();
  readonly cancelled = output<void>();
}
