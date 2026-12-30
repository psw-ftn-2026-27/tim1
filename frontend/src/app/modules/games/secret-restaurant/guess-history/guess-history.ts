import { Component, input } from '@angular/core';
import { DistanceRing, GuessDto, GuessablePlaceDto } from '../../api/games-api-types';

// One guess together with the place it names, joined by the page.
export interface GuessRow {
  guess: GuessDto;
  place: GuessablePlaceDto;
}

export const RING_NAMES: Record<DistanceRing, string> = {
  Within300Meters: 'do 300 m',
  Within1Kilometer: 'od 300 m do 1 km',
  Within3Kilometers: 'od 1 do 3 km',
  Farther: 'više od 3 km',
};

@Component({
  selector: 'app-guess-history',
  styleUrl: './guess-history.scss',
  templateUrl: './guess-history.html',
})
export class GuessHistory {
  readonly rows = input.required<GuessRow[]>();

  protected readonly ringNames = RING_NAMES;
}
