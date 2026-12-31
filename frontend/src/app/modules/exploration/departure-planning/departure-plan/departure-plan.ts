import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { FormField, form, max, min } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Weather, WeatherVisit } from '../../../../shared/ui/weather/weather';
import { DeparturePlanDto, PlannedStopDto, TransportMode } from '../../api/exploration-api-types';

// The timeline shows the day from 06:00 to midnight, in minutes after midnight.
const TIMELINE_START = 6 * 60;
const TIMELINE_END = 24 * 60;
const AXIS_HOURS = [6, 9, 12, 15, 18, 21, 24];

// "HH:mm" or "HH:mm:ss" from the server, as minutes after midnight.
function toMinutes(time: string): number {
  const [hours, minutes] = time.split(':').map(Number);
  return hours * 60 + minutes;
}

function twoDigits(value: number): string {
  return value.toString().padStart(2, '0');
}

// The date input holds the local day as "yyyy-MM-dd".
function localToday(): string {
  const now = new Date();
  return `${now.getFullYear()}-${twoDigits(now.getMonth() + 1)}-${twoDigits(now.getDate())}`;
}

@Component({
  imports: [FormField, RouterLink, Weather],
  selector: 'app-departure-plan',
  styleUrl: './departure-plan.scss',
  templateUrl: './departure-plan.html',
})
export class DeparturePlan {
  protected readonly axisHours = AXIS_HOURS;

  readonly id = input.required<string>();

  // The departure is minutes after midnight, moved by the slider in 15-minute steps.
  protected readonly form = form(signal({ date: localToday(), departure: 9 * 60 + 30 }), (path) => {
    min(path.departure, TIMELINE_START);
    max(path.departure, TIMELINE_END - 15);
  });

  // Null until the tourist picks one; the server then uses walking or the first measured transport.
  private readonly pickedTransport = signal<TransportMode | null>(null);

  protected readonly plan = httpResource<DeparturePlanDto>(() => {
    const { date, departure } = this.form().value();
    if (date === '') {
      return undefined;
    }
    const transport = this.pickedTransport();
    const query = `date=${date}&departure=${this.formatMinute(departure)}`;
    return `/api/exploration/tours/${this.id()}/departure-plan?${query}${transport === null ? '' : `&transport=${transport}`}`;
  });

  // Null while a new plan is on the way; the weather then keeps the forecast it has.
  protected readonly areaCenter = computed(() =>
    this.plan.hasValue() ? this.plan.value().area.center : null,
  );

  // What the weather is shown for, or null when there is no day or the visit cannot be planned.
  protected readonly visit = computed<WeatherVisit | null>(() => {
    const { date, departure } = this.form().value();
    if (date === '' || this.plan.error()) return null;
    return {
      date,
      from: departure,
      to: this.plan.hasValue() ? this.plan.value().finishMinute : null,
    };
  });

  // The window of the day on the axis, or null when the tour cannot be done in full that day.
  protected readonly windowBand = computed(() => {
    const window = this.plan.hasValue() ? this.plan.value().window : null;
    return window === null ? null : this.band(toMinutes(window.from), toMinutes(window.to) + 15);
  });

  protected pickTransport(transport: TransportMode): void {
    this.pickedTransport.set(transport);
  }

  protected stopName(stop: PlannedStopDto): string {
    return stop.name ?? `Stop ${stop.position}`;
  }

  // Minutes after midnight as "HH:mm"; past midnight the next day is marked.
  protected formatMinute(minute: number): string {
    const time = `${twoDigits(Math.floor((minute % 1440) / 60))}:${twoDigits(minute % 60)}`;
    return minute >= 1440 ? `${time} (+1 day)` : time;
  }

  protected formatDuration(minutes: number): string {
    const hours = Math.floor(minutes / 60);
    return hours === 0 ? `${minutes} min` : `${hours}h ${twoDigits(minutes % 60)}min`;
  }

  protected areaKm(radiusMeters: number): string {
    return (radiusMeters / 1000).toFixed(1);
  }

  // Left offset and width, in percent of the timeline, of a stretch of the day.
  protected band(from: number, to: number): { left: number; width: number } {
    const span = TIMELINE_END - TIMELINE_START;
    const start = Math.min(Math.max(from, TIMELINE_START), TIMELINE_END);
    const end = Math.min(Math.max(to, TIMELINE_START), TIMELINE_END);
    return { left: ((start - TIMELINE_START) / span) * 100, width: ((end - start) / span) * 100 };
  }

  protected openBand(from: string, to: string): { left: number; width: number } {
    return this.band(toMinutes(from), toMinutes(to));
  }

  // The marker runs from the arrival through the wait and the stay.
  protected visitBand(stop: PlannedStopDto): { left: number; width: number } {
    return this.band(stop.arrivalMinute, stop.arrivalMinute + stop.waitMinutes + stop.stayMinutes);
  }

  protected axisLeft(hour: number): number {
    return this.band(hour * 60, hour * 60).left;
  }
}
