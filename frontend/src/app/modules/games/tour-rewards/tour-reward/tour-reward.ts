import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PostcardPreview } from '../../../../shared/ui/postcard-preview/postcard-preview';
import { serverMessage } from '../../../../shared/util/server-message';
import { PostcardDto, TourRewardStatusDto } from '../../api/games-api-types';
import { TourRewards } from '../tour-rewards';

@Component({
  selector: 'app-tour-reward',
  imports: [PostcardPreview, RouterLink],
  templateUrl: './tour-reward.html',
  styleUrl: './tour-reward.scss',
})
export class TourReward {
  protected readonly signedIn = inject(Auth).isLoggedIn;
  private readonly rewards = inject(TourRewards);
  readonly sessionId = input.required<string>();

  protected readonly status = httpResource<TourRewardStatusDto>(
    () => this.signedIn() ? `/api/games/tour-rewards/${this.sessionId()}` : undefined,
  );
  protected readonly postcard = httpResource<PostcardDto>(() =>
    this.status.hasValue() && this.status.value().reward
      ? `/api/games/postcards/${this.sessionId()}`
      : undefined,
  );
  protected readonly loadError = computed(() =>
    serverMessage(this.status.error(), 'Nismo uspeli da učitamo nagradu.'),
  );
  protected readonly noPostcard = computed(() => {
    const failure = this.postcard.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });
  protected readonly claiming = signal(false);
  protected readonly claimError = signal<string | null>(null);

  protected async claim(): Promise<void> {
    if (this.claiming() || this.status.isLoading()) return;
    this.claiming.set(true);
    this.claimError.set(null);
    try {
      await this.rewards.claim(this.sessionId());
      this.status.reload();
    } catch (failure) {
      this.claimError.set(serverMessage(failure, 'Nismo uspeli da preuzmemo nagradu. Pokušaj ponovo.'));
    } finally {
      this.claiming.set(false);
    }
  }
}
