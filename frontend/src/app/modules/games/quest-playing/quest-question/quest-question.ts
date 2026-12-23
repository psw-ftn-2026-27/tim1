import { Component, input, output } from '@angular/core';
import { QuestPlayQuestionDto } from '../../api/games-api-types';

@Component({
  selector: 'app-quest-question',
  templateUrl: './quest-question.html',
  styleUrl: './quest-question.scss',
})
export class QuestQuestion {
  readonly question = input.required<QuestPlayQuestionDto>();
  readonly disabled = input(false);
  readonly selected = input<number | null>(null);
  readonly selectAnswer = output<number>();
  readonly submitAnswer = output<void>();
}
