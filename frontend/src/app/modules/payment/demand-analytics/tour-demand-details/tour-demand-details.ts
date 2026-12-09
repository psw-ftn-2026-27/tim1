import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { formatAmount } from '../../../../shared/util/format-amount';
import {
  DailyPurchasesDto,
  DemandMinimum,
  SuggestionKind,
  TourDemandDetailsDto,
} from '../../api/payment-api-types';

const SUGGESTION_TITLES: Record<SuggestionKind, string> = {
  Discount: 'Offer a discount',
  PriceReview: 'Review the price',
  Bundle: 'Offer it in a bundle',
};

const MINIMUM_LABELS: Record<DemandMinimum, string> = {
  SettledAdders: 'Tourists who added the tour at least 14 days ago',
  CatalogTours: 'Tours in the catalog',
  EarlierPurchases: 'Purchases in the 30 days before the last 30',
};

// Dani stižu po UTC-u, pa se i prikazuju po UTC-u, da se stub ne pomeri na susedni dan.
const CHART_DAY = new Intl.DateTimeFormat('en-GB', {
  day: 'numeric',
  month: 'short',
  timeZone: 'UTC',
});

// Oznaka datuma stoji ispod svakog petog dana, računajući od današnjeg.
const DAY_LABEL_EVERY = 5;

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-tour-demand-details',
  styleUrl: './tour-demand-details.scss',
  templateUrl: './tour-demand-details.html',
})
export class TourDemandDetails {
  readonly tourId = input.required<string>();

  protected readonly details = httpResource<TourDemandDetailsDto>(
    () => `/api/payment/analytics/${this.tourId()}`,
  );

  // Tuđa i nepostojeća tura daju isti 404, pa stranica za obe kaže isto (P1).
  protected readonly notFound = computed(() => {
    const error = this.details.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly maxPurchases = computed(() => {
    const days = this.details.value()?.dailyPurchases ?? [];
    return Math.max(0, ...days.map((day) => day.purchases));
  });

  protected readonly totalPurchases = computed(() => {
    const days = this.details.value()?.dailyPurchases ?? [];
    return days.reduce((total, day) => total + day.purchases, 0);
  });

  // Korak podeoka y-ose: 1 dok je najviše 5 kupovina dnevno, inače oko četiri podeoka.
  protected readonly axisStep = computed(() => {
    const max = this.maxPurchases();
    return max <= 5 ? 1 : Math.ceil(max / 4);
  });

  // Vrh y-ose je prvi podeok iznad najvećeg dana; bar 1, da i grafikon bez kupovina ima osu.
  protected readonly axisTop = computed(() => {
    const step = this.axisStep();
    return Math.max(1, Math.ceil(this.maxPurchases() / step) * step);
  });

  // Podeoci y-ose, od vrha ka nuli.
  protected readonly axisTicks = computed(() => {
    const ticks: number[] = [];
    for (let tick = this.axisTop(); tick >= 0; tick -= this.axisStep()) {
      ticks.push(tick);
    }
    return ticks;
  });

  protected readonly suggestionTitles = SUGGESTION_TITLES;
  protected readonly minimumLabels = MINIMUM_LABELS;
  protected readonly formatAmount = formatAmount;

  // Položaj podeoka ili visina stuba, u procentima visine grafikona.
  protected heightOf(purchases: number): number {
    return (purchases / this.axisTop()) * 100;
  }

  protected isLabelledDay(day: DailyPurchasesDto, days: DailyPurchasesDto[]): boolean {
    return (days.length - 1 - days.indexOf(day)) % DAY_LABEL_EVERY === 0;
  }

  // Dan sa servera ("2026-12-09", po UTC-u) u kratkom obliku "9 Dec".
  protected formatDay(day: string): string {
    return CHART_DAY.format(new Date(day));
  }

  protected describeDay(day: DailyPurchasesDto): string {
    return `${this.formatDay(day.day)}: ${day.purchases} ${day.purchases === 1 ? 'purchase' : 'purchases'}`;
  }
}
