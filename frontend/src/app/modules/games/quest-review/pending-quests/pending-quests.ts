import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { QuestReviewSummaryDto } from '../../api/games-api-types';

@Component({
  selector: 'app-pending-quests',
  imports: [RouterLink, UserLink],
  templateUrl: './pending-quests.html',
  styleUrl: './pending-quests.scss',
})
export class PendingQuests {
  protected readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly quests = httpResource<PageResult<QuestReviewSummaryDto>>(
    () => '/api/games/quests/review?page=' + this.page() + '&pageSize=' + this.pageSize,
  );

  protected goToPage(page: number): void {
    this.page.set(page);
  }
}
