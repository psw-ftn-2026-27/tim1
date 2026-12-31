import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { TourStatisticsDto } from '../../api/exploration-api-types';

// The three colour levels of a keypoint, by the share of sessions that reached it.
interface ReachLevel {
  label: string;
  badge: string;
}

@Component({
  imports: [Map, RouterLink],
  selector: 'app-tour-statistics-details',
  styleUrl: './tour-statistics-details.scss',
  templateUrl: './tour-statistics-details.html',
})
export class TourStatisticsDetails {
  readonly tourId = input.required<string>();

  protected readonly statistics = httpResource<TourStatisticsDto>(
    () => `/api/exploration/tour-statistics/${this.tourId()}`,
  );

  // 404: the tour is not the author's, or it was never published.
  protected readonly notFound = computed(() => {
    const failure = this.statistics.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  // The shared map shows only the numbers of the keypoints, so the colour level is shown in the list next to it.
  protected readonly pins = computed<MapPin[]>(() =>
    this.statistics.hasValue()
      ? this.statistics.value().keypoints.map((k, index) => ({ ...k.location, kind: 'keypoint' as const, number: index + 1 }))
      : [],
  );

  protected reachLevel(percentage: number): ReachLevel {
    if (percentage <= 33) return { label: 'do 33 %', badge: 'badge--danger' };
    if (percentage <= 66) return { label: 'do 66 %', badge: 'badge--warning' };
    return { label: 'preko 66 %', badge: 'badge--success' };
  }

  protected formatPercentage(value: number): string {
    return `${Math.round(value)} %`;
  }

  // Seconds as "1 h 5 min", "12 min 30 s" or "45 s".
  protected formatDuration(seconds: number): string {
    const total = Math.round(seconds);
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    const rest = total % 60;
    if (hours > 0) return `${hours} h ${minutes} min`;
    if (minutes > 0) return `${minutes} min ${rest} s`;
    return `${rest} s`;
  }
}
