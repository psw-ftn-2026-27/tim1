import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SaveExplorationAreaDto } from '../../api/games-api-types';
import {
  ExplorationAreaForm,
  createExplorationAreaForm,
} from '../exploration-area-form/exploration-area-form';
import { ExplorationAreaManagement } from '../exploration-area-management';

@Component({
  imports: [ExplorationAreaForm, RouterLink],
  selector: 'app-create-exploration-area',
  styleUrl: './create-exploration-area.scss',
  templateUrl: './create-exploration-area.html',
})
export class CreateExplorationArea {
  private readonly explorationAreaManagement = inject(ExplorationAreaManagement);
  private readonly router = inject(Router);

  protected readonly fields = createExplorationAreaForm();

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async create(dto: SaveExplorationAreaDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.explorationAreaManagement.create(dto);
      await this.router.navigate(['/games/exploration-areas']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the area.'));
    } finally {
      this.pending.set(false);
    }
  }
}
