import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { Map, MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { PricedTourDto, TourSearchDto } from '../../api/exploration-api-types';
import { TourBrowsing } from '../tour-browsing';
import { TourCard } from '../tour-card/tour-card';
import { TourPagination } from '../tour-pagination/tour-pagination';
import { TourCriteria, TourSearch } from '../tour-search/tour-search';

const PAGE_SIZE = 20;

const EMPTY_CRITERIA: TourCriteria = {
  title: '',
  difficulties: [],
  transports: [],
  tags: [],
  minPrice: null,
  maxPrice: null,
  minLength: null,
  maxLength: null,
  visitDate: '',
  visitDeparture: '',
  visitTransport: null,
  sort: 'Newest',
};

@Component({
  imports: [FormField, Map, RouterLink, TourCard, TourPagination, TourSearch],
  selector: 'app-tour-map',
  styleUrl: './tour-map.scss',
  templateUrl: './tour-map.html',
})
export class TourMap {
  private readonly tourBrowsing = inject(TourBrowsing);

  protected readonly pageSize = PAGE_SIZE;

  // The criteria of the last search. The filters start empty and show these after "Search".
  protected readonly criteria = signal<TourCriteria>(EMPTY_CRITERIA);

  // The centre the tourist clicked on the map; null until the first click.
  protected readonly center = signal<MapPin | null>(null);

  // The radius as typed, in kilometres. It is read only when "Search" is clicked.
  private readonly radiusModel = signal({ radius: '' });
  protected readonly radiusForm = form(this.radiusModel);

  // The message under the radius field when the search could not be saved.
  protected readonly radiusError = signal<string | null>(null);
  protected readonly searching = signal(false);

  // The search the results are shown for. A new page repeats it with another page number.
  private readonly search = signal<TourSearchDto>(this.toSearch(EMPTY_CRITERIA, null));
  protected readonly page = signal(1);

  private readonly query = computed(() => {
    const s = this.search();
    const params = new URLSearchParams();

    if (s.title !== null && s.title !== '') {
      params.append('title', s.title);
    }
    for (const difficulty of s.difficulties) {
      params.append('difficulties', difficulty);
    }
    for (const transport of s.transports) {
      params.append('transports', transport);
    }
    for (const tag of s.tags) {
      params.append('tags', tag);
    }
    if (s.minPrice !== null) {
      params.append('minPrice', String(s.minPrice));
    }
    if (s.maxPrice !== null) {
      params.append('maxPrice', String(s.maxPrice));
    }
    if (s.minLength !== null) {
      params.append('minLength', String(s.minLength));
    }
    if (s.maxLength !== null) {
      params.append('maxLength', String(s.maxLength));
    }
    if (s.centerLatitude !== null) {
      params.append('centerLatitude', String(s.centerLatitude));
    }
    if (s.centerLongitude !== null) {
      params.append('centerLongitude', String(s.centerLongitude));
    }
    if (s.radiusKm !== null) {
      params.append('radiusKm', String(s.radiusKm));
    }
    if (s.visitDate !== null && s.visitDeparture !== null) {
      params.append('visitDate', s.visitDate);
      params.append('visitDeparture', s.visitDeparture);
      if (s.visitTransport !== null) {
        params.append('visitTransport', s.visitTransport);
      }
    }
    params.append('sort', s.sort);
    params.append('page', String(this.page()));
    params.append('pageSize', String(PAGE_SIZE));

    return params.toString();
  });

  protected readonly tours = httpResource<PageResult<PricedTourDto>>(
    () => `/api/exploration/tours/published?${this.query()}`,
  );

  // Every tour of the page is pinned where its first keypoint is.
  protected readonly pins = computed<MapPin[]>(() =>
    this.tours.hasValue() ? this.tours.value().items.map((tour) => tour.firstKeypointLocation) : [],
  );

  protected chooseCenter(point: MapPin): void {
    this.center.set(point);
  }

  // "Search": with a chosen centre the search is saved first, and only then are the results shown.
  protected async runSearch(criteria: TourCriteria): Promise<void> {
    this.radiusError.set(null);
    const center = this.center();
    const search = this.toSearch(criteria, center);

    if (center !== null) {
      this.searching.set(true);
      try {
        await this.tourBrowsing.recordLocationSearch(search);
      } catch (failure) {
        this.radiusError.set(serverMessage(failure, 'The search could not be run.'));
        return;
      } finally {
        this.searching.set(false);
      }
    }

    this.criteria.set(criteria);
    this.search.set(search);
    this.page.set(1);
  }

  protected goToPage(page: number): void {
    this.page.set(page);
  }

  // The criteria from the filters, with the area when a centre is chosen. An empty radius is sent as null,
  // so the server rejects the incomplete area.
  private toSearch(criteria: TourCriteria, center: MapPin | null): TourSearchDto {
    const radiusText = this.radiusModel().radius.trim();
    return {
      title: criteria.title === '' ? null : criteria.title,
      difficulties: criteria.difficulties,
      transports: criteria.transports,
      tags: criteria.tags,
      minPrice: criteria.minPrice,
      maxPrice: criteria.maxPrice,
      minLength: criteria.minLength,
      maxLength: criteria.maxLength,
      centerLatitude: center === null ? null : center.latitude,
      centerLongitude: center === null ? null : center.longitude,
      radiusKm: center === null || radiusText === '' ? null : Number(radiusText),
      // The visit time is sent only complete; the transport alone means nothing.
      ...(criteria.visitDate !== '' && criteria.visitDeparture !== ''
        ? {
            visitDate: criteria.visitDate,
            visitDeparture: criteria.visitDeparture,
            visitTransport: criteria.visitTransport,
          }
        : { visitDate: null, visitDeparture: null, visitTransport: null }),
      sort: criteria.sort,
    };
  }
}
