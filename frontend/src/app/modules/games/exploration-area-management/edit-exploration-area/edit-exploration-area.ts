import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { ExplorationAreaDto, SaveExplorationAreaDto } from '../../api/games-api-types';
import {
  ExplorationAreaForm,
  createExplorationAreaForm,
} from '../exploration-area-form/exploration-area-form';
import { ExplorationAreaManagement } from '../exploration-area-management';

@Component({
  imports: [ExplorationAreaForm, Map, RouterLink],
  selector: 'app-edit-exploration-area',
  styleUrl: './edit-exploration-area.scss',
  templateUrl: './edit-exploration-area.html',
})
export class EditExplorationArea {
  private readonly explorationAreaManagement = inject(ExplorationAreaManagement);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly area = httpResource<ExplorationAreaDto>(
    () => `/api/games/exploration-areas/${this.id()}`,
  );

  // The read-only map shows the area's center as its only pin.
  protected readonly centerPins = computed<MapPin[]>(() =>
    this.area.hasValue() ? [this.area.value().center] : [],
  );

  protected readonly fields = createExplorationAreaForm();

  protected readonly editing = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected coordinates(pin: MapPin): string {
    return `${pin.latitude.toFixed(5)}, ${pin.longitude.toFixed(5)}`;
  }

  protected startEdit(area: ExplorationAreaDto): void {
    this.error.set(null);
    this.fields().reset({
      name: area.name,
      description: area.description,
      radiusMeters: area.radiusMeters,
      center: area.center,
    });
    this.editing.set(true);
  }

  protected cancelEdit(): void {
    this.error.set(null);
    this.editing.set(false);
  }

  protected async update(dto: SaveExplorationAreaDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.explorationAreaManagement.update(this.id(), dto);
      await this.router.navigate(['/games/exploration-areas']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the area.'));
    } finally {
      this.pending.set(false);
    }
  }
}
