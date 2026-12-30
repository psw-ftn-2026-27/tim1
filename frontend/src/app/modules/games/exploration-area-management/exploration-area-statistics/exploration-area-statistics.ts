import { httpResource } from '@angular/common/http';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ExplorationAreaStatisticsDto } from '../../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-exploration-area-statistics',
  styleUrl: './exploration-area-statistics.scss',
  templateUrl: './exploration-area-statistics.html',
})
export class ExplorationAreaStatistics {
  readonly id = input.required<string>();

  protected readonly statistics = httpResource<ExplorationAreaStatisticsDto>(
    () => `/api/games/exploration-areas/${this.id()}/statistics`,
  );

  // 95 minutes reads as "1 h 35 min", 12.4 as "12 min".
  protected duration(minutes: number): string {
    const rounded = Math.round(minutes);
    if (rounded < 60) {
      return `${rounded} min`;
    }
    const hours = Math.floor(rounded / 60);
    const rest = rounded % 60;
    return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`;
  }
}
