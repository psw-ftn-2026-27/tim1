import { Component, ElementRef, computed, inject, input, output, signal } from '@angular/core';
import { TourDifficulty, TransportMode } from '../../api/exploration-api-types';
import { SearchArea } from '../serbia-map/serbia-map';
import { DIFFICULTY_LABELS, SEARCH_TOWNS, TRANSPORT_LABELS, formatPrice } from '../tour-look';
import { MY_LOCATION } from '../tour-address';
import { TourCriteria } from '../tour-search/tour-search';

export type FilterBox = 'area' | 'visit' | 'transport' | 'difficulty' | 'length' | 'price' | 'tags';

interface Chip {
  box: FilterBox;
  label: string;
  on: boolean;
}

const DEFAULT_RADIUS_KM = 80;
const LENGTH_LIMIT_KM = 100;
const MIN_LENGTH_GAP_KM = 5;
const DEFAULT_DEPARTURE = '10:00';
const BOX_WIDTH = 340;

// The filters as a row of buttons above the map. A button with an applied filter shows its value;
// a click opens its box, and every change is reported at once.
@Component({
  host: {
    '(document:pointerdown)': 'closeOutside($event)',
    '(document:keydown.escape)': 'open.set(null)',
  },
  selector: 'app-tour-filters',
  styleUrl: './tour-filters.scss',
  templateUrl: './tour-filters.html',
})
export class TourFilters {
  readonly criteria = input.required<TourCriteria>();
  readonly area = input.required<SearchArea | null>();
  readonly tags = input.required<string[]>();
  readonly priceLimit = input.required<number>();
  // Null when the user has no saved taste, so there is nothing to apply.
  readonly myTaste = input.required<boolean | null>();
  readonly areaMessage = input<string | null>(null);
  readonly criteriaChange = output<TourCriteria>();
  // "final" is false while the slider still moves.
  readonly areaChange = output<{ area: SearchArea | null; final: boolean }>();
  readonly myTasteChange = output<boolean>();
  readonly cleared = output<void>();
  readonly boxChange = output<FilterBox | null>();

  protected readonly open = signal<FilterBox | null>(null);
  protected readonly boxLeft = signal(0);
  protected readonly locating = signal<string | null>(null);

  protected readonly myLocation = MY_LOCATION;
  protected readonly towns = SEARCH_TOWNS;
  protected readonly lengthLimit = LENGTH_LIMIT_KM;
  protected readonly transports = Object.keys(TRANSPORT_LABELS) as TransportMode[];
  protected readonly difficulties = Object.keys(DIFFICULTY_LABELS) as TourDifficulty[];
  protected readonly transportLabels = TRANSPORT_LABELS;
  protected readonly difficultyLabels = DIFFICULTY_LABELS;
  protected readonly formatPrice = formatPrice;

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly chips = computed<Chip[]>(() => {
    const c = this.criteria();
    const area = this.area();
    const first = (values: string[], empty: string) =>
      values.length === 0 ? empty : values[0] + (values.length > 1 ? ` +${values.length - 1}` : '');
    const hasLength = c.minLength !== null || c.maxLength !== null;
    const hasPrice = c.minPrice !== null || c.maxPrice !== null;
    return [
      {
        box: 'area',
        label: area === null ? 'U blizini' : `Blizu: ${area.name}, ${area.radiusKm} km`,
        on: area !== null,
      },
      {
        box: 'visit',
        label:
          c.visitDate === ''
            ? 'Kada krećeš'
            : `${this.shortDate(c.visitDate)} u ${c.visitDeparture}`,
        on: c.visitDate !== '',
      },
      {
        box: 'transport',
        label: first(
          c.transports.map((mode) => TRANSPORT_LABELS[mode]),
          'Prevoz',
        ),
        on: c.transports.length > 0,
      },
      {
        box: 'difficulty',
        label: first(
          c.difficulties.map((value) => DIFFICULTY_LABELS[value]),
          'Težina',
        ),
        on: c.difficulties.length > 0,
      },
      {
        box: 'length',
        label: hasLength
          ? this.range(c.minLength, c.maxLength, (value) => `${value} km`)
          : 'Dužina',
        on: hasLength,
      },
      {
        box: 'price',
        label: hasPrice ? this.range(c.minPrice, c.maxPrice, formatPrice) : 'Cena',
        on: hasPrice,
      },
      { box: 'tags', label: first(c.tags, 'Tagovi'), on: c.tags.length > 0 },
    ];
  });

  protected readonly anyFilter = computed(
    () => this.chips().some((chip) => chip.on) || this.criteria().title !== '' || this.myTaste(),
  );

  protected toggleBox(box: FilterBox, event: Event): void {
    const next = this.open() === box ? null : box;
    if (next !== null && event.currentTarget instanceof HTMLElement) {
      const host = this.host.nativeElement.getBoundingClientRect();
      const button = event.currentTarget.getBoundingClientRect();
      const page = window.innerWidth - host.left - BOX_WIDTH - 12;
      this.boxLeft.set(Math.max(0, Math.min(button.left - host.left, page)));
    }
    this.locating.set(null);
    this.setOpen(next);
  }

  // A click on the map while the area box is open chooses a place, so it keeps the box open.
  protected closeOutside(event: Event): void {
    const target = event.target;
    if (this.open() === null || !(target instanceof Element)) return;
    if (this.host.nativeElement.contains(target)) return;
    if (this.open() === 'area' && target.closest('app-serbia-map')) return;
    this.setOpen(null);
  }

  protected close(): void {
    this.setOpen(null);
  }

  protected toggleTransport(mode: TransportMode): void {
    this.change({ transports: this.toggled(this.criteria().transports, mode) });
  }

  protected toggleDifficulty(difficulty: TourDifficulty): void {
    this.change({ difficulties: this.toggled(this.criteria().difficulties, difficulty) });
  }

  protected toggleTag(tag: string): void {
    this.change({ tags: this.toggled(this.criteria().tags, tag) });
  }

  // The visit time is a day and a departure together; the transport may stay open.
  protected setVisitDate(event: Event): void {
    const visitDate = this.valueOf(event);
    if (visitDate === '') this.clearVisit();
    else {
      this.change({
        visitDate,
        visitDeparture: this.criteria().visitDeparture || DEFAULT_DEPARTURE,
      });
    }
  }

  protected setVisitDeparture(event: Event): void {
    this.change({ visitDeparture: this.valueOf(event) || DEFAULT_DEPARTURE });
  }

  protected setVisitTransport(mode: TransportMode): void {
    this.change({ visitTransport: this.criteria().visitTransport === mode ? null : mode });
  }

  protected clearVisit(): void {
    this.change({ visitDate: '', visitDeparture: '', visitTransport: null });
  }

  // A slider at its end means no limit on that side.
  protected setMinLength(event: Event): void {
    const top = (this.criteria().maxLength ?? LENGTH_LIMIT_KM) - MIN_LENGTH_GAP_KM;
    const value = Math.min(Number(this.valueOf(event)), top);
    this.change({ minLength: value <= 0 ? null : value });
  }

  protected setMaxLength(event: Event): void {
    const bottom = (this.criteria().minLength ?? 0) + MIN_LENGTH_GAP_KM;
    const value = Math.max(Number(this.valueOf(event)), bottom);
    this.change({ maxLength: value >= LENGTH_LIMIT_KM ? null : value });
  }

  protected setMinPrice(event: Event): void {
    const top = this.criteria().maxPrice ?? this.priceLimit();
    const value = Math.min(Number(this.valueOf(event)), top);
    this.change({ minPrice: value <= 0 ? null : value });
  }

  protected setMaxPrice(event: Event): void {
    const value = Math.max(Number(this.valueOf(event)), this.criteria().minPrice ?? 0);
    this.change({ maxPrice: value >= this.priceLimit() ? null : value });
  }

  protected chooseTown(town: (typeof SEARCH_TOWNS)[number]): void {
    this.locating.set(null);
    this.setArea(town.name, town.location.latitude, town.location.longitude);
  }

  // The browser asks for permission only after this click.
  protected chooseMyLocation(): void {
    this.locating.set('Tražim te…');
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        this.locating.set(null);
        this.setArea(MY_LOCATION, coords.latitude, coords.longitude);
      },
      () => this.locating.set('Ne vidim gde si. Izaberi mesto ispod ili klikni na mapu.'),
      { timeout: 6000 },
    );
  }

  protected setRadius(event: Event, final: boolean): void {
    const area = this.area();
    if (area === null) return;
    const radiusKm = Number(this.valueOf(event));
    this.areaChange.emit({ area: { ...area, radiusKm }, final });
  }

  protected clearArea(): void {
    this.areaChange.emit({ area: null, final: true });
  }

  protected change(part: Partial<TourCriteria>): void {
    this.criteriaChange.emit({ ...this.criteria(), ...part });
  }

  private setArea(name: string, latitude: number, longitude: number): void {
    const radiusKm = this.area()?.radiusKm ?? DEFAULT_RADIUS_KM;
    this.areaChange.emit({
      area: { name, center: { latitude, longitude }, radiusKm },
      final: true,
    });
  }

  private setOpen(box: FilterBox | null): void {
    this.open.set(box);
    this.boxChange.emit(box);
  }

  private toggled<T>(values: T[], value: T): T[] {
    return values.includes(value) ? values.filter((v) => v !== value) : [...values, value];
  }

  private valueOf(event: Event): string {
    return event.target instanceof HTMLInputElement ? event.target.value : '';
  }

  private shortDate(date: string): string {
    const [, month, day] = date.split('-').map(Number);
    return `${day}.${month}.`;
  }

  private range(min: number | null, max: number | null, label: (value: number) => string): string {
    if (min === null) return `do ${label(max ?? 0)}`;
    return max === null ? `od ${label(min)}` : `${min}–${label(max)}`;
  }
}
