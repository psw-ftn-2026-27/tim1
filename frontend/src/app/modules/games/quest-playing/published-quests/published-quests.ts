import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { PublishedQuestDto } from '../../api/games-api-types';

@Component({
  selector: 'app-published-quests',
  imports: [RouterLink],
  templateUrl: './published-quests.html',
  styleUrl: './published-quests.scss',
})
export class PublishedQuests {
  protected readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly quests = httpResource<PageResult<PublishedQuestDto>>(
    () => '/api/games/quests/play?page=' + this.page() + '&pageSize=' + this.pageSize,
  );

  protected goToPage(page: number): void {
    this.page.set(page);
  }
}
