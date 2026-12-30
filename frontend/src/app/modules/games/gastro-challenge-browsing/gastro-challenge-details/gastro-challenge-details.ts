import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { GastroChallengeDto } from '../../api/games-api-types';

@Component({
  imports: [Map, RouterLink],
  selector: 'app-gastro-challenge-details',
  styleUrl: './gastro-challenge-details.scss',
  templateUrl: './gastro-challenge-details.html',
})
export class GastroChallengeDetails {
  readonly id = input.required<string>();

  protected readonly challenge = httpResource<GastroChallengeDto>(
    () => `/api/games/gastro-challenges/${this.id()}`,
  );

  protected readonly notFound = computed(() => {
    const failure = this.challenge.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  // The shared map cannot draw a circle yet, so it shows the area's center as its only pin.
  protected readonly pins = computed<MapPin[]>(() =>
    this.challenge.hasValue() ? [this.challenge.value().center] : [],
  );

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
