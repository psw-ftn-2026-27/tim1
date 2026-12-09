import { Component, computed, input, output, signal } from '@angular/core';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';

@Component({
  selector: 'app-player-position-map',
  imports: [Map],
  templateUrl: './player-position-map.html',
})
export class PlayerPositionMap {
  readonly savePosition = input.required<(position: MapPin) => Promise<void>>();
  readonly referencePins = input<readonly MapPin[]>([]);
  readonly initialPosition = input<MapPin | null>(null);
  readonly disabled = input(false);
  readonly saved = output<MapPin>();
  readonly saving = output<boolean>();

  protected readonly selected = signal<MapPin | null>(null);
  protected readonly pending = signal(false);
  protected readonly succeeded = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly position = computed(() => this.selected() ?? this.initialPosition());
  protected readonly pins = computed(() => {
    const position = this.position();
    return position ? [...this.referencePins(), position] : this.referencePins();
  });

  protected async select(position: MapPin): Promise<void> {
    if (this.pending() || this.disabled()) return;
    this.selected.set(position);
    this.error.set(null);
    this.succeeded.set(false);
    this.pending.set(true);
    this.saving.emit(true);
    try {
      await this.savePosition()(position);
      this.succeeded.set(true);
      this.saved.emit(position);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Poziciju nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
      this.saving.emit(false);
    }
  }
}
