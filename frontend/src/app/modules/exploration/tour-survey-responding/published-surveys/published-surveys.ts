import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import {
  PublishedTourSurveyDto,
  TourSurveyAnswerFilter,
} from '../../api/exploration-api-types';
import { TourPagination } from '../../tour-browsing/tour-pagination/tour-pagination';

const PAGE_SIZE = 10;

@Component({
  imports: [RouterLink, TourPagination],
  selector: 'app-published-surveys',
  styleUrl: './published-surveys.scss',
  templateUrl: './published-surveys.html',
})
export class PublishedSurveys {
  protected readonly pageSize = PAGE_SIZE;
  protected readonly filters: { value: TourSurveyAnswerFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Answered', label: 'Answered' },
    { value: 'Unanswered', label: 'Unanswered' },
  ];

  protected readonly filter = signal<TourSurveyAnswerFilter>('All');
  protected readonly page = signal(1);

  protected readonly surveys = httpResource<PageResult<PublishedTourSurveyDto>>(
    () =>
      `/api/exploration/tour-surveys/published?filter=${this.filter()}&page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  // A new filter starts again from the first page.
  protected changeFilter(filter: TourSurveyAnswerFilter): void {
    this.filter.set(filter);
    this.page.set(1);
  }

  protected goToPage(page: number): void {
    this.page.set(page);
  }
}
