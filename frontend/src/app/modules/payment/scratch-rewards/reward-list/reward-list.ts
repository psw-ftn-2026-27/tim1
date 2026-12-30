import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { ScratchRewardDto } from '../../api/payment-api-types';
import { ScratchRewards } from '../scratch-rewards';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-reward-list',
  styleUrl: './reward-list.scss',
  templateUrl: './reward-list.html',
})
export class RewardList {
  private readonly scratchRewards = inject(ScratchRewards);

  protected readonly pageSize = 10;
  protected readonly page = signal(1);

  protected readonly rewardPage = httpResource<PageResult<ScratchRewardDto>>(
    () => `/api/payment/scratch-rewards?page=${this.page()}&pageSize=${this.pageSize}`,
  );

  // Nagrada čije dugme „Withdraw" čeka drugi klik
  protected readonly confirmingId = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected pageCount(totalCount: number): number {
    return Math.max(1, Math.ceil(totalCount / this.pageSize));
  }

  // Server šalje datum bez vremena, pa se čita i prikazuje u UTC da se dan ne pomeri
  protected formatDate(isoDate: string): string {
    return new Date(isoDate).toLocaleDateString('en-GB', {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  // Prvi klik traži potvrdu, drugi povlači nagradu; posle komande lista se ponovo čita
  protected async withdraw(reward: ScratchRewardDto): Promise<void> {
    this.error.set(null);
    if (this.confirmingId() !== reward.id) {
      this.confirmingId.set(reward.id);
      return;
    }

    this.pending.set(true);
    try {
      await this.scratchRewards.withdrawReward(reward.id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not withdraw the reward.'));
    } finally {
      this.confirmingId.set(null);
      this.rewardPage.reload();
      this.pending.set(false);
    }
  }
}
