import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { ExplorationAreaSummaryDto } from '../../api/games-api-types';
import { ExplorationAreaManagement } from '../exploration-area-management';

@Component({
  imports: [RouterLink],
  selector: 'app-exploration-areas',
  styleUrl: './exploration-areas.scss',
  templateUrl: './exploration-areas.html',
})
export class ExplorationAreas {
  private readonly explorationAreaManagement = inject(ExplorationAreaManagement);

  // Administrators make every area, so the list is short and not paged.
  protected readonly areas = httpResource<ExplorationAreaSummaryDto[]>(
    () => '/api/games/exploration-areas',
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly deletingId = signal<string | null>(null);

  protected async publish(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.explorationAreaManagement.publish(id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not publish the area.'));
    } finally {
      this.areas.reload();
      this.pending.set(false);
    }
  }

  protected async archive(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.explorationAreaManagement.archive(id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not archive the area.'));
    } finally {
      this.areas.reload();
      this.pending.set(false);
    }
  }

  protected startDelete(id: string): void {
    this.error.set(null);
    this.deletingId.set(id);
  }

  protected cancelDelete(): void {
    this.deletingId.set(null);
  }

  protected async confirmDelete(id: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.explorationAreaManagement.delete(id);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the area.'));
    } finally {
      this.deletingId.set(null);
      this.areas.reload();
      this.pending.set(false);
    }
  }
}
