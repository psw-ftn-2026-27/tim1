import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Forecast, ForecastDay, WeatherForecast, WeatherLocation } from './weather-forecast';
import { findWarnings, HEAT_TEMPERATURE, LIKELY_PRECIPITATION } from './weather-warnings';
import { WeatherIcon } from './weather-icon/weather-icon';

// A visit on a chosen day, in minutes after that day's midnight; it may end after midnight.
export interface WeatherVisit {
  date: string;
  from: number;
  // Null while the end is not known yet; the day is then shown without warnings.
  to: number | null;
}

const LISTED_DAYS = 5;

const WEEKDAY = new Intl.DateTimeFormat('en-GB', { weekday: 'short', timeZone: 'UTC' });

// The forecast for a place: the next five days, or one day when a visit is given. The page owns
// the card and its title. It reads the forecast itself, like the map reads its routes; the page
// passes only the location.
@Component({
  imports: [RouterLink, WeatherIcon],
  selector: 'app-weather',
  styleUrl: './weather.scss',
  templateUrl: './weather.html',
})
export class Weather {
  private readonly weatherForecast = inject(WeatherForecast);

  // Null while the page does not know the location; the last forecast then stays on the screen.
  readonly location = input.required<WeatherLocation | null>();
  readonly visit = input<WeatherVisit | null>(null);
  // An optional button next to the source, for a page where the user acts on the forecast.
  readonly link = input<{ text: string; path: string } | null>(null);

  protected readonly heatTemperature = HEAT_TEMPERATURE;

  protected readonly forecast = signal<Forecast | null>(null);
  protected readonly failed = signal(false);

  // Today and the days after it
  protected readonly listedDays = computed(() => this.forecast()?.days.slice(0, LISTED_DAYS) ?? []);

  // The day of the visit, or null when the forecast does not reach it
  protected readonly visitDay = computed(
    () => this.forecast()?.days.find((day) => day.date === this.visit()?.date) ?? null,
  );

  // The warnings for the visit, or for what is left of today
  protected readonly warnings = computed(() => {
    const forecast = this.forecast();
    if (forecast === null) return findWarnings([]);

    const visit = this.visit();
    if (visit === null) {
      const today = forecast.days[0].date;
      const currentHour = this.currentHourAt(forecast);
      return findWarnings(
        forecast.hours.filter((hour) => hour.start.startsWith(today) && hour.start >= currentHour),
      );
    }

    const { from, to } = visit;
    if (to === null) return findWarnings([]);
    const midnight = Date.parse(`${visit.date}T00:00Z`);
    return findWarnings(
      forecast.hours.filter((hour) => {
        const start = (Date.parse(`${hour.start}Z`) - midnight) / 60_000;
        return start < to && start + 60 > from;
      }),
    );
  });

  // Snow only when the warned day is a snowy one
  protected readonly warningName = computed(() => {
    const day = this.visit() === null ? this.listedDays()[0] : this.visitDay();
    return day ? this.precipitationName(day) : 'Rain';
  });

  constructor() {
    // Reason: the forecast comes from an outside service through a promise, which has to be
    // asked again when the location changes.
    effect((onCleanup) => {
      const location = this.location();
      if (location === null) return;

      let outdated = false;
      onCleanup(() => (outdated = true));
      this.forecast.set(null);
      this.failed.set(false);
      this.weatherForecast.load(location).then(
        (forecast) => {
          if (!outdated) this.forecast.set(forecast);
        },
        () => {
          if (!outdated) this.failed.set(true);
        },
      );
    });
  }

  protected dayName(day: ForecastDay, index: number): string {
    return index === 0 ? 'Today' : WEEKDAY.format(new Date(`${day.date}T00:00Z`));
  }

  protected precipitationName(day: ForecastDay): string {
    return day.condition === 'Snow' ? 'Snow' : 'Rain';
  }

  protected isWet(day: ForecastDay): boolean {
    return (day.precipitationChance ?? 0) >= LIKELY_PRECIPITATION;
  }

  // The hour it is now at the location, in the form the forecast uses
  private currentHourAt(forecast: Forecast): string {
    const localNow = new Date(Date.now() + forecast.utcOffsetSeconds * 1000);
    return `${localNow.toISOString().slice(0, 13)}:00`;
  }
}
