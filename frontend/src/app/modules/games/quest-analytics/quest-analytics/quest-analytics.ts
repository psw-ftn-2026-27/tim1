import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { QuestAnalyticsDto } from '../../api/games-api-types';

@Component({
  selector: 'app-quest-analytics',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './quest-analytics.html',
  styleUrl: './quest-analytics.scss',
})
export class QuestAnalytics {
  readonly id = input.required<string>();

  protected readonly analytics = httpResource<QuestAnalyticsDto>(
    () => '/api/games/quests/' + this.id() + '/analytics',
  );
  protected readonly errorStatus = computed(() => {
    const error = this.analytics.error();
    return error instanceof HttpErrorResponse ? error.status : null;
  });

  protected formatDuration(seconds: number | null): string {
    if (seconds === null) return 'Nema dovoljno podataka';
    if (seconds > 0 && seconds < 1) return 'Manje od 1 s';

    const totalSeconds = Math.round(seconds);
    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const remainingSeconds = totalSeconds % 60;
    const parts = [];
    if (hours > 0) parts.push(`${hours} h`);
    if (minutes > 0) parts.push(`${minutes} min`);
    if (remainingSeconds > 0 || parts.length === 0) parts.push(`${remainingSeconds} s`);
    return parts.join(' ');
  }
}
