import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { FinishedGastroChallengeDto, OngoingGastroChallengeDto } from '../../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-gastro-challenges',
  styleUrl: './gastro-challenges.scss',
  templateUrl: './gastro-challenges.html',
})
export class GastroChallenges {
  private readonly auth = inject(Auth);

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  // The server returns only ongoing challenges, the one that ends first at the top.
  protected readonly challenges = httpResource<OngoingGastroChallengeDto[]>(
    () => '/api/games/gastro-challenges',
  );

  private readonly pageSize = 20;
  protected readonly page = signal(1);

  // The most recently finished challenge is at the top.
  protected readonly finishedChallenges = httpResource<PageResult<FinishedGastroChallengeDto>>(
    () => `/api/games/gastro-challenges/finished?page=${this.page()}&pageSize=${this.pageSize}`,
  );

  protected readonly totalPages = computed(() =>
    this.finishedChallenges.hasValue()
      ? Math.ceil(this.finishedChallenges.value().totalCount / this.pageSize)
      : 0,
  );

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
