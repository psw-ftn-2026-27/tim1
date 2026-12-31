import { Location } from '@angular/common';
import { httpResource } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { FormField, debounce, form } from '@angular/forms/signals';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  CoordinateDto,
  PricedTourDto,
  TourPreferenceDto,
  TourPreviewDto,
  TourSortOrder,
} from '../../api/exploration-api-types';
import { sketchRoute } from '../serbia-map/serbia-drawing';
import { SearchArea, SerbiaMap, TourPin } from '../serbia-map/serbia-map';
import { readAddress, writeAddress } from '../tour-address';
import { TourBrowsing } from '../tour-browsing';
import { FilterBox, TourFilters } from '../tour-filters/tour-filters';
import { formatTourCount } from '../tour-look';
import { TourMorph } from '../tour-morph';
import { TourCriteria } from '../tour-search/tour-search';
import { TourTile } from '../tour-tile/tour-tile';

// The map shows every tour, so the list asks for the most the server returns at once.
const PAGE_SIZE = 100;
const DEFAULT_PRICE_LIMIT = 500;
const APPROACH_AFTER_MS = 170;
const RETURN_AFTER_MS = 320;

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
  host: { class: 'theme-light' },
  imports: [FormField, RouterLink, RouterOutlet, SerbiaMap, TourFilters, TourTile],
  selector: 'app-tour-list',
  styleUrl: './tour-list.scss',
  templateUrl: './tour-list.html',
})
export class TourList {
  protected readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly location = inject(Location);
  private readonly morph = inject(TourMorph);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly pageSize = PAGE_SIZE;
  protected readonly formatTourCount = formatTourCount;
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // Only a logged-in user has preferences; for a guest the address is undefined and nothing is requested.
  private readonly preferences = httpResource<TourPreferenceDto | null>(() =>
    this.auth.isLoggedIn() ? '/api/exploration/tour-preferences/mine' : undefined,
  );
  private readonly tagOptions = httpResource<string[]>(() =>
    this.auth.isLoggedIn() ? '/api/exploration/tour-preferences/available-tags' : undefined,
  );
  protected readonly tags = computed(() =>
    this.tagOptions.hasValue() ? this.tagOptions.value() : [],
  );

  // The "?q=" of the address ("Show all" in the header). It becomes the text of the search and takes
  // the place of the preferences, because the visitor asked for this text.
  readonly q = input<string>();
  // The text this page wrote into the address itself; seeing it again is not a new search.
  private ownText: string | null = null;
  // Read once; from then on the page changes the address, not the other way round.
  private readonly start = readAddress(window.location.search);
  private readonly searchModel = linkedSignal<string, { text: string }>({
    source: () => this.q()?.trim() ?? '',
    computation: (text, previous) =>
      previous && !this.isNewText(text) ? previous.value : { text },
  });
  protected readonly searchForm = form(this.searchModel, (path) => {
    debounce(path.text, 300);
  });

  private readonly preferenceCriteria = computed<TourCriteria | null>(() => {
    const preferences = this.preferences.hasValue() ? this.preferences.value() : null;
    if (preferences === null) return null;
    return {
      ...EMPTY_CRITERIA,
      difficulties: preferences.difficulties,
      transports: preferences.transport === null ? [] : [preferences.transport],
      tags: preferences.tags,
    };
  });

  // Null until the user changes a filter; until then the saved taste applies, if it is marked for
  // search. It starts over whenever the address changes.
  private readonly userCriteria = linkedSignal<string, TourCriteria | null>({
    source: () => this.q()?.trim() ?? '',
    computation: (text, previous) => {
      if (!previous) return this.start?.criteria ?? null;
      return this.isNewText(text) ? null : previous.value;
    },
  });
  protected readonly criteria = computed<TourCriteria>(() => {
    const saved = this.preferences.hasValue() ? this.preferences.value() : null;
    const start = saved?.opensSearch === true && !this.q() ? this.preferenceCriteria() : null;
    const chosen = this.userCriteria() ?? start ?? EMPTY_CRITERIA;
    return { ...chosen, title: this.searchModel().text.trim() };
  });

  // Whether the filters are exactly the saved taste; null when there is none.
  protected readonly myTaste = computed<boolean | null>(() => {
    const taste = this.preferenceCriteria();
    if (taste === null) return null;
    const { difficulties, transports, tags } = this.criteria();
    const same = (a: string[], b: string[]) =>
      a.length === b.length && a.every((value) => b.includes(value));
    return (
      same(difficulties, taste.difficulties) &&
      same(transports, taste.transports) &&
      same(tags, taste.tags)
    );
  });

  protected readonly area = signal<SearchArea | null>(this.start?.area ?? null);
  // A tour is open over the list, so the address belongs to it.
  private readonly tourOpen = signal(false);
  protected readonly areaMessage = signal<string | null>(null);
  protected readonly openBox = signal<FilterBox | null>(null);

  protected readonly page = linkedSignal(() => {
    this.criteria();
    this.area();
    return 1;
  });

  private readonly query = computed(() => {
    const c = this.criteria();
    const area = this.area();
    const params = new URLSearchParams();
    if (c.title !== '') params.append('title', c.title);
    c.difficulties.forEach((difficulty) => params.append('difficulties', difficulty));
    c.transports.forEach((transport) => params.append('transports', transport));
    c.tags.forEach((tag) => params.append('tags', tag));
    if (c.minPrice !== null) params.append('minPrice', String(c.minPrice));
    if (c.maxPrice !== null) params.append('maxPrice', String(c.maxPrice));
    if (c.minLength !== null) params.append('minLength', String(c.minLength));
    if (c.maxLength !== null) params.append('maxLength', String(c.maxLength));
    if (area !== null) {
      params.append('centerLatitude', String(area.center.latitude));
      params.append('centerLongitude', String(area.center.longitude));
      params.append('radiusKm', String(area.radiusKm));
    }
    // The visit time is sent only complete; the transport alone means nothing.
    if (c.visitDate !== '' && c.visitDeparture !== '') {
      params.append('visitDate', c.visitDate);
      params.append('visitDeparture', c.visitDeparture);
      if (c.visitTransport !== null) params.append('visitTransport', c.visitTransport);
    }
    params.append('sort', c.sort);
    params.append('page', String(this.page()));
    params.append('pageSize', String(PAGE_SIZE));
    return params.toString();
  });

  // Not requested until the preferences are settled, so the first request already has the default
  // filter. The server shows tours only to logged-in users.
  protected readonly tours = httpResource<PageResult<PricedTourDto>>(() =>
    this.auth.isLoggedIn() && !this.preferences.isLoading()
      ? `/api/exploration/tours/published?${this.query()}`
      : undefined,
  );
  // The last answer stays on screen while a changed filter loads the next one.
  protected readonly shown = linkedSignal<
    PageResult<PricedTourDto> | null,
    PageResult<PricedTourDto> | null
  >({
    source: () => (this.tours.hasValue() ? this.tours.value() : null),
    computation: (answer, previous) => answer ?? previous?.value ?? null,
  });
  protected readonly items = computed(() => this.shown()?.items ?? []);
  protected readonly errorMessage = computed(() =>
    serverMessage(this.tours.error(), 'Ture nisu mogle da se učitaju.'),
  );

  protected readonly pins = computed<TourPin[]>(() =>
    this.items().map(({ id, name, firstKeypointLocation }) => ({
      id,
      name,
      location: firstKeypointLocation,
    })),
  );

  // The end of the price slider: the dearest tour seen so far, so it never moves back.
  protected readonly priceLimit = linkedSignal<PricedTourDto[], number>({
    source: this.items,
    computation: (tours, previous) =>
      Math.max(
        previous?.value ?? DEFAULT_PRICE_LIMIT,
        ...tours.map(({ price }) => Math.ceil(price / 100) * 100),
      ),
  });

  // The tour under the mouse, and a moment later the one the map approaches.
  protected readonly hoveredId = signal<string | null>(null);
  private readonly approachedId = signal<string | null>(null);
  private readonly approached = httpResource<TourPreviewDto>(() =>
    this.approachedId() === null
      ? undefined
      : `/api/exploration/tours/${this.approachedId()}/preview`,
  );
  protected readonly route = computed(() => {
    if (this.approachedId() === null || !this.approached.hasValue()) return null;
    const { keypoints } = this.approached.value();
    return keypoints.length === 0 ? null : sketchRoute(keypoints.map(({ location }) => location));
  });
  private hoverTimer = 0;

  // Only a text from outside starts a new search. An opened tour has no text in its address, and
  // the list under it must stay as it was.
  private isNewText(text: string): boolean {
    return text !== '' && text !== this.ownText;
  }

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => this.dragSheet());
    destroyRef.onDestroy(() => clearTimeout(this.hoverTimer));

    // The address is outside the page. It is replaced without a navigation, so a filter makes no
    // step in the history and no page view in the analytics.
    effect(() => {
      const query = writeAddress({ criteria: this.criteria(), area: this.area() });
      if (this.tourOpen() || !this.location.path().split('?')[0].endsWith('/exploration')) return;
      this.ownText = this.criteria().title;
      this.location.replaceState('/exploration', query, history.state);
    });
  }

  protected tourOpened(open: boolean): void {
    this.tourOpen.set(open);
  }

  protected applyCriteria(criteria: TourCriteria): void {
    this.userCriteria.set(criteria);
  }

  protected applyTaste(on: boolean): void {
    this.applyCriteria(on ? (this.preferenceCriteria() ?? EMPTY_CRITERIA) : EMPTY_CRITERIA);
  }

  protected clearFilters(): void {
    this.searchModel.set({ text: '' });
    this.applyCriteria(EMPTY_CRITERIA);
    this.area.set(null);
    this.areaMessage.set(null);
  }

  protected changeSort(event: Event): void {
    if (!(event.target instanceof HTMLSelectElement)) return;
    this.applyCriteria({ ...this.criteria(), sort: event.target.value as TourSortOrder });
  }

  protected chooseOnMap(center: CoordinateDto): void {
    void this.changeArea({
      area: { name: 'tačke na mapi', center, radiusKm: this.area()?.radiusKm ?? 80 },
      final: true,
    });
  }

  // Every finished choice of an area is saved too, because the authors' statistics count it.
  protected async changeArea({ area, final }: { area: SearchArea | null; final: boolean }) {
    this.area.set(area);
    this.areaMessage.set(null);
    if (area === null || !final || !this.isExplorer()) return;
    const c = this.criteria();
    const hasVisit = c.visitDate !== '' && c.visitDeparture !== '';
    try {
      await this.tourBrowsing.recordLocationSearch({
        title: c.title === '' ? null : c.title,
        difficulties: c.difficulties,
        transports: c.transports,
        tags: c.tags,
        minPrice: c.minPrice,
        maxPrice: c.maxPrice,
        minLength: c.minLength,
        maxLength: c.maxLength,
        centerLatitude: area.center.latitude,
        centerLongitude: area.center.longitude,
        radiusKm: area.radiusKm,
        visitDate: hasVisit ? c.visitDate : null,
        visitDeparture: hasVisit ? c.visitDeparture : null,
        visitTransport: hasVisit ? c.visitTransport : null,
        sort: c.sort,
      });
    } catch (failure) {
      this.areaMessage.set(serverMessage(failure, 'Pretraga po mestu nije uspela.'));
    }
  }

  protected enter(tourId: string, fromPin: boolean): void {
    clearTimeout(this.hoverTimer);
    this.hoveredId.set(tourId);
    this.hoverTimer = window.setTimeout(() => {
      if (fromPin) this.scrollToTile(tourId);
      else if (window.innerWidth > 860) this.approachedId.set(tourId);
    }, APPROACH_AFTER_MS);
  }

  protected leave(): void {
    clearTimeout(this.hoverTimer);
    this.hoveredId.set(null);
    this.hoverTimer = window.setTimeout(() => this.approachedId.set(null), RETURN_AFTER_MS);
  }

  protected remember(tour: PricedTourDto): void {
    clearTimeout(this.hoverTimer);
    this.morph.remember(tour, 'card');
  }

  protected openFromPin(tourId: string): void {
    const tour = this.items().find(({ id }) => id === tourId);
    if (!tour) return;
    clearTimeout(this.hoverTimer);
    this.morph.remember(tour, 'pin');
    void this.router.navigate(['/exploration/tour', tourId]);
  }

  private scrollToTile(tourId: string): void {
    this.host.nativeElement
      .querySelector(`[data-tour-card="${tourId}"]`)
      ?.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
  }

  // On a phone the list is a sheet over the map: open, half open, or down to its heading.
  private dragSheet(): void {
    const sheet = this.host.nativeElement.querySelector<HTMLElement>('.panel');
    const handle = this.host.nativeElement.querySelector<HTMLElement>('.handle');
    if (!sheet || !handle) return;
    let position = 46;
    let startY = 0;
    let startPosition = 0;
    let travelled = -1; // below 0 while nobody drags
    const place = (percent: number) => {
      position = percent;
      sheet.style.setProperty('--sheet', `${percent}%`);
    };
    handle.addEventListener('pointerdown', (event) => {
      handle.setPointerCapture(event.pointerId);
      startY = event.clientY;
      startPosition = position;
      travelled = 0;
      sheet.classList.add('dragged');
    });
    handle.addEventListener('pointermove', (event) => {
      if (travelled < 0) return;
      const moved = event.clientY - startY;
      travelled = Math.max(travelled, Math.abs(moved));
      const percent = startPosition + (moved / sheet.offsetHeight) * 100;
      place(Math.max(0, Math.min(88, percent)));
    });
    const release = () => {
      if (travelled < 0) return;
      sheet.classList.remove('dragged');
      const stops = [0, 46, 100 - 11000 / sheet.offsetHeight];
      if (travelled < 6) place(position < 20 ? 46 : 0);
      else {
        place(
          stops.reduce((best, stop) =>
            Math.abs(stop - position) < Math.abs(best - position) ? stop : best,
          ),
        );
      }
      travelled = -1;
    };
    handle.addEventListener('pointerup', release);
    handle.addEventListener('pointercancel', release);
    // The keyboard sends a click without a pointer.
    handle.addEventListener('click', (event) => {
      if (event.detail === 0) place(position < 20 ? 46 : 0);
    });
  }
}
