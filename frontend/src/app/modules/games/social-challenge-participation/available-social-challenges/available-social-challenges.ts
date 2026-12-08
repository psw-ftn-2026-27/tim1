import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { AvailableSocialChallengeDto } from '../../api/games-api-types';

@Component({
  selector: 'app-available-social-challenges',
  imports: [RouterLink],
  templateUrl: './available-social-challenges.html',
  styleUrl: './available-social-challenges.scss',
})
export class AvailableSocialChallenges {
  protected readonly pageSize = 6;
  protected readonly page = signal(1);
  protected readonly challenges = httpResource<PageResult<AvailableSocialChallengeDto>>(
    () => `/api/games/play/social-challenges?page=${this.page()}&pageSize=${this.pageSize}`,
  );
}
