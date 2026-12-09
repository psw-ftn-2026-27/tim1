import { Component, computed, input } from '@angular/core';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { QuestReviewDetailDto } from '../../api/games-api-types';

@Component({
  selector: 'app-quest-review-content',
  imports: [Map, ProtectedImage],
  templateUrl: './quest-review-content.html',
  styleUrl: './quest-review-content.scss',
})
export class QuestReviewContent {
  readonly quest = input.required<QuestReviewDetailDto>();
  readonly photoBaseUrl = input.required<string>();

  protected readonly pins = computed<MapPin[]>(() => {
    const { startingQuiz, steps } = this.quest();
    const locations = steps.map(({ latitude, longitude }) => ({ latitude, longitude }));
    if (startingQuiz && startingQuiz.latitude !== null && startingQuiz.longitude !== null) {
      locations.unshift({ latitude: startingQuiz.latitude, longitude: startingQuiz.longitude });
    }
    return locations;
  });
}
