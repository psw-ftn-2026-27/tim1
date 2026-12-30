import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { TourPagination } from '../../tour-browsing/tour-pagination/tour-pagination';
import {
  TourSuggestionDto,
  TourSurveyAnswerDto,
  TourSurveyResultsDto,
} from '../../api/exploration-api-types';

const PAGE_SIZE = 10;

@Component({
  imports: [Map, RouterLink, TourPagination],
  selector: 'app-survey-results',
  styleUrl: './survey-results.scss',
  templateUrl: './survey-results.html',
})
export class SurveyResults {
  // The survey's id, from the route.
  readonly id = input.required<string>();

  protected readonly pageSize = PAGE_SIZE;

  protected readonly results = httpResource<TourSurveyResultsDto>(
    () => `/api/exploration/tour-surveys/${this.id()}/results`,
  );

  // The server answers 204 with no body when the survey has fewer than 5 answers; the value is then null.
  protected readonly suggestion = httpResource<TourSuggestionDto | null>(
    () => `/api/exploration/tour-surveys/${this.id()}/tour-suggestion`,
  );

  // Declining only hides the section until the next visit.
  protected readonly declined = signal(false);

  protected readonly page = signal(1);

  protected readonly answers = httpResource<PageResult<TourSurveyAnswerDto>>(
    () => `/api/exploration/tour-surveys/${this.id()}/responses?page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  protected readonly showAreaOnly = signal(false);

  // The location of the answer picked in the table; the map then shows only that pin.
  protected readonly focusedLocation = signal<MapPin | null>(null);

  // The shared map shows plain pins: one picked location, only the centre of the most demanded
  // area, or all locations. A map with a single pin centres and zooms on it.
  protected readonly pins = computed<MapPin[]>(() => {
    if (!this.results.hasValue()) {
      return [];
    }
    const focused = this.focusedLocation();
    if (focused !== null) {
      return [focused];
    }
    const { locations, mostDemandedArea } = this.results.value();
    if (this.showAreaOnly() && mostDemandedArea !== null) {
      return [mostDemandedArea.center];
    }
    return locations;
  });

  protected decline(): void {
    this.declined.set(true);
  }

  protected goToPage(page: number): void {
    this.page.set(page);
  }

  protected showLocation(location: MapPin): void {
    this.focusedLocation.set(location);
  }

  protected toggleAreaOnly(): void {
    this.focusedLocation.set(null);
    this.showAreaOnly.set(!this.showAreaOnly());
  }

  protected showAllLocations(): void {
    this.focusedLocation.set(null);
    this.showAreaOnly.set(false);
  }
}
