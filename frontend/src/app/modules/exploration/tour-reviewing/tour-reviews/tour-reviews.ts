import { DatePipe, DecimalPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, input, linkedSignal, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { formatLength } from '../../../../shared/util/format-length';
import {
  TourReviewListItemDto,
  TourReviewOverviewDto,
  TourReviewSortOrder,
} from '../../api/exploration-api-types';

const PAGE_SIZE = 10;

// One bar of the rating distribution: how many reviews gave this rating, and their share.
interface RatingBar {
  rating: number;
  count: number;
  percent: number;
}

@Component({
  imports: [DatePipe, DecimalPipe, FormField, ProtectedImage, RouterLink, UserLink],
  selector: 'app-tour-reviews',
  styleUrl: './tour-reviews.scss',
  templateUrl: './tour-reviews.html',
})
export class TourReviews {
  // The tour's id, from the route.
  readonly id = input.required<string>();

  protected readonly sortOptions: { value: TourReviewSortOrder; label: string }[] = [
    { value: 'Newest', label: 'Najnovije prvo' },
    { value: 'Oldest', label: 'Najstarije prvo' },
    { value: 'HighestRating', label: 'Najviša ocena prvo' },
    { value: 'LowestRating', label: 'Najniža ocena prvo' },
  ];

  protected readonly sortForm = form(signal({ sort: 'Newest' as TourReviewSortOrder }));

  // Back to the first page whenever the order changes.
  protected readonly page = linkedSignal(() => {
    this.sortForm.sort().value();
    return 1;
  });

  protected readonly overview = httpResource<TourReviewOverviewDto>(
    () => `/api/exploration/tour-reviews/tours/${this.id()}/overview`,
  );

  protected readonly reviews = httpResource<PageResult<TourReviewListItemDto>>(() => {
    const params = new URLSearchParams();
    params.append('sort', this.sortForm.sort().value());
    params.append('page', String(this.page()));
    params.append('pageSize', String(PAGE_SIZE));
    return `/api/exploration/tour-reviews/tours/${this.id()}?${params}`;
  });

  // From 5 down to 1, the way rating distributions are usually read.
  protected readonly ratingBars = computed<RatingBar[]>(() => {
    if (!this.overview.hasValue()) {
      return [];
    }
    const { reviewCount, ratingCounts } = this.overview.value().rating;
    return [5, 4, 3, 2, 1].map((rating) => {
      const count = ratingCounts[rating - 1] ?? 0;
      return { rating, count, percent: reviewCount === 0 ? 0 : (100 * count) / reviewCount };
    });
  });

  // The stars next to the average show it rounded to a whole rating.
  protected readonly roundedAverage = computed(() =>
    Math.round(this.overview.hasValue() ? (this.overview.value().rating.averageRating ?? 0) : 0),
  );

  protected readonly pageCount = computed(() =>
    this.reviews.hasValue() ? Math.max(1, Math.ceil(this.reviews.value().totalCount / PAGE_SIZE)) : 1,
  );

  protected readonly formatLength = formatLength;

  protected stars(rating: number): string {
    return '★'.repeat(rating) + '☆'.repeat(5 - rating);
  }

  protected imageUrl(reviewId: string, imageId: string): string {
    return `/api/exploration/tour-reviews/${reviewId}/images/${imageId}`;
  }
}
