import { Component, computed, input, output, signal } from '@angular/core';
import { type MapPin } from '../../../../shared/ui/map/map';
import { QuizPlayStateDto } from '../../api/games-api-types';
import { PlayerPositionMap } from '../../social-challenge-participation/player-position-map/player-position-map';

@Component({
  selector: 'app-quiz-activation',
  imports: [PlayerPositionMap],
  templateUrl: './quiz-activation.html',
  styleUrl: './quiz-activation.scss',
})
export class QuizActivation {
  readonly state = input.required<QuizPlayStateDto>();
  readonly pending = input(false);
  readonly savePosition = input.required<(position: MapPin) => Promise<void>>();
  // The server's message when activation was refused (too far away, invalid position).
  readonly error = input<string | null>(null);
  readonly activated = output<MapPin>();

  protected readonly position = signal<MapPin | null>(null);
  protected readonly savingPosition = signal(false);
  protected readonly quizPin = computed<MapPin[]>(() => {
    const { latitude, longitude } = this.state();
    return latitude !== null && longitude !== null ? [{ latitude, longitude }] : [];
  });

  protected activate(): void {
    if (this.pending() || this.savingPosition()) return;

    if (this.quizPin().length === 0) {
      this.activated.emit({ latitude: 0, longitude: 0 });
      return;
    }
    const position = this.position();
    if (position) {
      this.activated.emit(position);
    }
  }

  protected positionSaving(saving: boolean): void {
    this.savingPosition.set(saving);
    if (saving) this.position.set(null);
  }
}
