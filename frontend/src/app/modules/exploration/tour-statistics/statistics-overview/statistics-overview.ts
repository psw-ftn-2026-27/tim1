import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TourStatisticsOverviewDto } from '../../api/exploration-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-statistics-overview',
  styleUrl: './statistics-overview.scss',
  templateUrl: './statistics-overview.html',
})
export class StatisticsOverview {
  protected readonly overview = httpResource<TourStatisticsOverviewDto>(
    () => '/api/exploration/tour-statistics',
  );

  protected formatPercentage(value: number): string {
    return `${Math.round(value)} %`;
  }
}
