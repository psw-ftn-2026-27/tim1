import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatLength } from '../../../../shared/util/format-length';
import { PricedTourDto, WeekdayRunDto } from '../../api/exploration-api-types';

// The card shows at most this many tags; the rest are counted as "+N more".
const SHOWN_TAGS = 3;

@Component({
  imports: [RouterLink],
  selector: 'app-tour-card',
  styleUrl: './tour-card.scss',
  templateUrl: './tour-card.html',
})
export class TourCard {
  readonly tour = input.required<PricedTourDto>();

  protected readonly formatLength = formatLength;

  // The server calls the middle difficulty "Moderate"; the screen shows "Medium".
  protected readonly difficulty = computed(() =>
    this.tour().difficulty === 'Moderate' ? 'Medium' : this.tour().difficulty,
  );

  protected readonly shownTags = computed(() => this.tour().tags.slice(0, SHOWN_TAGS));
  protected readonly hiddenTagCount = computed(() =>
    Math.max(0, this.tour().tags.length - SHOWN_TAGS),
  );

  // "About 2h 30min walking": the legs and the stays, without waiting.
  protected readonly estimate = computed(() => {
    const summary = this.tour().summary;
    if (summary === null) {
      return null;
    }
    const hours = Math.floor(summary.estimatedMinutes / 60);
    const minutes = summary.estimatedMinutes % 60;
    const duration = hours === 0 ? `${minutes}min` : `${hours}h ${minutes}min`;
    return `About ${duration} ${summary.transport === 'Walking' ? 'walking' : `by ${summary.transport.toLowerCase()}`}`;
  });

  // "Mon–Fri 09:30–12:00", or "Sun: not in full" for days without a full visit.
  protected runLabel(run: WeekdayRunDto): string {
    const days =
      run.firstDay === run.lastDay
        ? run.firstDay.slice(0, 3)
        : `${run.firstDay.slice(0, 3)}–${run.lastDay.slice(0, 3)}`;
    return run.from === null || run.to === null
      ? `${days}: not in full`
      : `${days} ${run.from.slice(0, 5)}–${run.to.slice(0, 5)}`;
  }
}
