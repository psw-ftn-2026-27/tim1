import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { ChallengeType, TravelStatisticsDto } from '../../api/social-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-my-travels',
  styleUrl: './my-travels.scss',
  templateUrl: './my-travels.html',
})
export class MyTravels {
  protected readonly auth = inject(Auth);

  protected readonly travels = httpResource<TravelStatisticsDto>(
    () => '/api/social/profiles/mine/travels',
  );

  protected readonly challengeLabels: Record<ChallengeType, string> = {
    Quiz: 'Quizzes',
    Social: 'Social challenges',
    Location: 'Location challenges',
    Quest: 'Quests',
  };

  // One bar per month; the best month fills the whole height of the chart.
  protected readonly bars = computed(() => {
    const months = this.travels.hasValue() ? this.travels.value().experienceByMonth : [];
    const highest = Math.max(1, ...months.map((item) => item.experiencePoints));
    return months.map((item) => ({
      month: item.month,
      label: this.formatMonth(item.month),
      experiencePoints: item.experiencePoints,
      height: (item.experiencePoints / highest) * 100,
    }));
  });

  // The server sends the first day of the month without a time, which is read as UTC.
  private formatMonth(value: string): string {
    return new Date(value).toLocaleDateString('en-US', { month: 'short', timeZone: 'UTC' });
  }
}
