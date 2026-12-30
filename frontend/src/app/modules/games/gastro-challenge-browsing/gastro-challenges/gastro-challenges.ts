import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { OngoingGastroChallengeDto } from '../../api/games-api-types';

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

  protected formatDateTime(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
