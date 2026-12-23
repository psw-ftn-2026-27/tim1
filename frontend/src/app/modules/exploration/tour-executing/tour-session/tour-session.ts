import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Map, type MapPin, type MapRouteRequest } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { CurrentPositionDto, TourExecutionDto } from '../../api/exploration-api-types';
import { currentPositionUrl } from '../../user-positioning/user-positioning';
import { TourExecuting } from '../tour-executing';

@Component({
  imports: [Map, RouterLink],
  selector: 'app-tour-session',
  styleUrl: './tour-session.scss',
  templateUrl: './tour-session.html',
})
export class TourSession {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly session = httpResource<TourExecutionDto>(
    () => `/api/exploration/tour-executions/${this.id()}`,
  );

  // The tourist's saved position, only to show it on the map; the server reads it on its own.
  protected readonly position = httpResource<CurrentPositionDto | null>(() => currentPositionUrl);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly currentPosition = computed<MapPin | null>(() =>
    this.position.hasValue() ? this.position.value() : null,
  );

  protected readonly nextKeypoint = computed(() => {
    if (!this.session.hasValue()) return null;
    const session = this.session.value();
    return session.keypoints.find((k) => k.id === session.nextKeypointId) ?? null;
  });

  protected readonly reachedCount = computed(() =>
    this.session.hasValue() ? this.session.value().keypoints.filter((k) => k.reached).length : 0,
  );

  protected readonly allReached = computed(
    () => this.session.hasValue() && this.session.value().keypoints.every((k) => k.reached),
  );

  // The tourist's position and the next keypoint.
  protected readonly pins = computed<MapPin[]>(() => {
    const pins: MapPin[] = [];
    const position = this.currentPosition();
    const next = this.nextKeypoint();
    if (position) pins.push(position);
    if (next) pins.push(next.location);
    return pins;
  });

  // A walking route from the tourist to the next keypoint, when both are known.
  protected readonly routeRequest = computed<MapRouteRequest | null>(() => {
    const position = this.currentPosition();
    const next = this.nextKeypoint();
    return position && next ? { points: [position, next.location], mode: 'Walking' } : null;
  });

  protected async checkPosition(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourExecuting.checkPosition(this.id());
    } catch (failure) {
      // 404: the tourist has no saved position yet.
      this.error.set(
        failure instanceof HttpErrorResponse && failure.status === 404
          ? 'Prvo postavi svoju poziciju u simulatoru pozicije, pa proveri ponovo.'
          : serverMessage(failure, 'Poziciju nije moguće proveriti.'),
      );
    } finally {
      this.session.reload();
      this.position.reload();
      this.pending.set(false);
    }
  }

  protected async complete(): Promise<void> {
    await this.end(() => this.tourExecuting.complete(this.id()), 'Turu nije moguće završiti.');
  }

  protected async abandon(): Promise<void> {
    await this.end(() => this.tourExecuting.abandon(this.id()), 'Turu nije moguće napustiti.');
  }

  // Completing or abandoning returns the tourist to the purchased tours.
  private async end(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
      await this.router.navigate(['/exploration/purchased']);
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
      this.session.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
