import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { QuestSummaryDto, SaveQuestDto } from '../../api/games-api-types';
import { QuestDetailsForm, createQuestDetailsForm } from '../quest-details-form/quest-details-form';
import { QuestManagement, questStatusLabel } from '../quest-management';

@Component({
  selector: 'app-my-quests',
  imports: [QuestDetailsForm, RouterLink],
  templateUrl: './my-quests.html',
  styleUrl: './my-quests.scss',
})
export class MyQuests {
  private readonly management = inject(QuestManagement);
  private readonly router = inject(Router);

  protected readonly quests = httpResource<QuestSummaryDto[]>(() => '/api/games/quests');
  protected readonly statusLabel = questStatusLabel;
  protected readonly fields = createQuestDetailsForm();
  protected readonly creating = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected startDraft(): void {
    this.fields().reset({ name: '', description: '', xpReward: 0 });
    this.error.set(null);
    this.creating.set(true);
  }

  protected async create(dto: SaveQuestDto): Promise<void> {
    if (this.pending()) return;
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.management.create(dto);
      this.creating.set(false);
      this.quests.reload();
      await this.router.navigate(['/games/quests', id, 'edit']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the draft.'));
    } finally {
      this.pending.set(false);
    }
  }
}
