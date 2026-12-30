import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  AvailabilityDto,
  AvailabilityExceptionDto,
  DayOfWeek,
  KeypointAvailabilityDto,
  OpeningIntervalDto,
  TourDto,
} from '../../api/exploration-api-types';
import { KeypointAvailabilityEditing } from '../keypoint-availability-editing';

const WEEK: DayOfWeek[] = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
];
const WEEKDAYS: DayOfWeek[] = ['Tuesday', 'Wednesday', 'Thursday', 'Friday'];

// One row of the weekly table. The times are "HH:mm", exactly as an <input type="time"> holds
// them; a day can have a second interval for a break in the middle of the day.
interface DayHours {
  open: boolean;
  from: string;
  to: string;
  split: boolean;
  from2: string;
  to2: string;
}

interface AvailabilityModel {
  alwaysOpen: boolean;
  // Null while the input is empty; saved as no stay.
  stayMinutes: number | null;
  days: Record<DayOfWeek, DayHours>;
  exceptions: AvailabilityExceptionDto[];
}

function closedDay(): DayHours {
  return { open: false, from: '', to: '', split: false, from2: '', to2: '' };
}

// The server sends "HH:mm:ss"; the time inputs show "HH:mm".
function shortTime(time: string): string {
  return time.slice(0, 5);
}

function toModel(availability: AvailabilityDto): AvailabilityModel {
  const days = Object.fromEntries(WEEK.map((day) => [day, closedDay()])) as Record<
    DayOfWeek,
    DayHours
  >;
  for (const interval of availability.weeklyHours) {
    const row = days[interval.day];
    if (!row.open) {
      Object.assign(row, {
        open: true,
        from: shortTime(interval.from),
        to: shortTime(interval.to),
      });
    } else {
      Object.assign(row, {
        split: true,
        from2: shortTime(interval.from),
        to2: shortTime(interval.to),
      });
    }
  }
  return {
    alwaysOpen: availability.alwaysOpen,
    stayMinutes: availability.stayMinutes,
    days,
    exceptions: availability.exceptions,
  };
}

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-tour-availability',
  styleUrl: './tour-availability.scss',
  templateUrl: './tour-availability.html',
})
export class TourAvailability {
  protected readonly week = WEEK;

  private readonly availabilityEditing = inject(KeypointAvailabilityEditing);

  readonly id = input.required<string>();

  // Only for the tour's name in the heading.
  protected readonly tour = httpResource<TourDto>(() => `/api/exploration/tours/mine/${this.id()}`);

  protected readonly keypoints = httpResource<KeypointAvailabilityDto[]>(
    () => `/api/exploration/tours/${this.id()}/availability`,
  );

  // The keypoint whose hours are in the form; the first one until the author picks another.
  private readonly selectedId = signal<string | null>(null);

  protected readonly selected = computed(() => {
    const list = this.keypoints.hasValue() ? this.keypoints.value() : [];
    return list.find((keypoint) => keypoint.keypointId === this.selectedId()) ?? list[0] ?? null;
  });

  // The form starts with the selected keypoint's saved hours and is refilled when the selection changes.
  private readonly model = linkedSignal<AvailabilityModel>(() => {
    const keypoint = this.selected();
    return toModel(
      keypoint?.availability ?? {
        alwaysOpen: true,
        stayMinutes: 0,
        weeklyHours: [],
        exceptions: [],
      },
    );
  });

  protected readonly form = form(this.model);

  // The exception being added: a date, and either closed or one interval.
  protected readonly exceptionForm = form(signal({ date: '', closed: true, from: '', to: '' }));

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly saved = signal(false);

  protected select(keypointId: string): void {
    this.selectedId.set(keypointId);
    this.error.set(null);
    this.saved.set(false);
  }

  protected summary(keypoint: KeypointAvailabilityDto): string {
    const availability = keypoint.availability;
    return availability.alwaysOpen
      ? 'Always open'
      : `${availability.weeklyHours.length} opening intervals`;
  }

  protected copyMondayToWeekdays(): void {
    const monday = this.form.days.Monday().value();
    for (const day of WEEKDAYS) {
      this.form.days[day]().value.set({ ...monday });
    }
  }

  protected addException(): void {
    const { date, closed, from, to } = this.exceptionForm().value();
    if (date === '' || (!closed && (from === '' || to === ''))) {
      this.error.set('Enter the date of the exception, and both times when it is not closed.');
      return;
    }
    const exception: AvailabilityExceptionDto = closed
      ? { date, from: null, to: null }
      : { date, from: `${from}:00`, to: `${to}:00` };
    this.form.exceptions().value.update((list) => [...list, exception]);
    this.exceptionForm().value.set({ date: '', closed: true, from: '', to: '' });
    this.error.set(null);
  }

  protected removeException(date: string): void {
    this.form
      .exceptions()
      .value.update((list) => list.filter((exception) => exception.date !== date));
  }

  protected exceptionLabel(exception: AvailabilityExceptionDto): string {
    return exception.from === null || exception.to === null
      ? `${exception.date}: closed`
      : `${exception.date}: ${shortTime(exception.from)}–${shortTime(exception.to)}`;
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    const keypoint = this.selected();
    if (keypoint === null) {
      return;
    }
    const value = this.form().value();
    const weeklyHours = value.alwaysOpen ? [] : this.weeklyHours(value.days);
    if (weeklyHours === null) {
      this.error.set('Enter both times for every open day and every second interval.');
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    this.saved.set(false);
    try {
      await this.availabilityEditing.setAvailability(this.id(), keypoint.keypointId, {
        alwaysOpen: value.alwaysOpen,
        stayMinutes: value.stayMinutes ?? 0,
        weeklyHours,
        exceptions: value.alwaysOpen ? [] : value.exceptions,
      });
      this.saved.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the opening hours.'));
    } finally {
      this.keypoints.reload();
      this.pending.set(false);
    }
  }

  // Null when an open day or a second interval is missing a time.
  private weeklyHours(days: Record<DayOfWeek, DayHours>): OpeningIntervalDto[] | null {
    const intervals: OpeningIntervalDto[] = [];
    for (const day of WEEK) {
      const row = days[day];
      if (!row.open) {
        continue;
      }
      if (row.from === '' || row.to === '' || (row.split && (row.from2 === '' || row.to2 === ''))) {
        return null;
      }
      intervals.push({ day, from: `${row.from}:00`, to: `${row.to}:00` });
      if (row.split) {
        intervals.push({ day, from: `${row.from2}:00`, to: `${row.to2}:00` });
      }
    }
    return intervals;
  }
}
