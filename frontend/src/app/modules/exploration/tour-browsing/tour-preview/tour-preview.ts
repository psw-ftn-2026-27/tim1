import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { Map } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { Weather } from '../../../../shared/ui/weather/weather';
import { formatLength } from '../../../../shared/util/format-length';
import { KeypointPreviewDto, TourPreviewDto } from '../../api/exploration-api-types';

// One place in the tour: a keypoint the server sent, or null for one that is only for buyers.
export interface KeypointRow {
  position: number;
  keypoint: KeypointPreviewDto | null;
}

@Component({
  imports: [Map, ProtectedImage, RouterLink, Weather],
  selector: 'app-tour-preview',
  styleUrl: './tour-preview.scss',
  templateUrl: './tour-preview.html',
})
export class TourPreview {
  readonly id = input.required<string>();

  protected readonly preview = httpResource<TourPreviewDto>(
    () => `/api/exploration/tours/${this.id()}/preview`,
  );

  protected readonly formatLength = formatLength;

  protected readonly errorMessage = computed(() =>
    serverMessage(this.preview.error(), 'Could not load the tour.'),
  );

  // The keypoint shown in the right panel; clicking another one in the list replaces it.
  protected readonly selectedId = signal<string | null>(null);

  protected readonly selected = computed<KeypointPreviewDto | null>(() => {
    if (!this.preview.hasValue()) return null;
    return this.preview.value().keypoints.find((k) => k.id === this.selectedId()) ?? null;
  });

  // The forecast is for the first keypoint this user may see, so no hidden location is revealed.
  protected readonly firstKeypoint = computed<KeypointPreviewDto | null>(() =>
    this.preview.hasValue() ? (this.preview.value().keypoints[0] ?? null) : null,
  );

  protected readonly planLink = computed(() => ({
    text: 'When to go?',
    path: `/exploration/tour/${this.id()}/plan`,
  }));

  // Every place of the tour in order; the places the server did not send are the locked ones.
  protected readonly rows = computed<KeypointRow[]>(() => {
    if (!this.preview.hasValue()) return [];
    const details = this.preview.value();
    return Array.from({ length: details.keypointCount }, (_, index) => ({
      position: index + 1,
      keypoint: details.keypoints.find((k) => k.position === index + 1) ?? null,
    }));
  });

  protected imageUrl(keypoint: KeypointPreviewDto): string {
    return `/api/exploration/tours/${this.id()}/preview/keypoints/${keypoint.id}/image`;
  }
}
