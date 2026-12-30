import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { formatDate } from '../../../../shared/util/format-date';
import { AreaLeaderboardDto } from '../../api/games-api-types';

const PAGE_SIZE = 20;

@Component({
  imports: [RouterLink, UserLink],
  selector: 'app-area-leaderboard',
  styleUrl: './area-leaderboard.scss',
  templateUrl: './area-leaderboard.html',
})
export class AreaLeaderboard {
  readonly id = input.required<string>();

  protected readonly page = signal(1);

  protected readonly leaderboard = httpResource<AreaLeaderboardDto>(
    () =>
      `/api/games/exploration/areas/${this.id()}/leaderboard?page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  protected readonly totalPages = computed(() =>
    this.leaderboard.hasValue()
      ? Math.max(1, Math.ceil(this.leaderboard.value().entries.totalCount / PAGE_SIZE))
      : 1,
  );

  protected readonly formatDate = formatDate;
}
