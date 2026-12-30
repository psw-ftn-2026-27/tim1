import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeypointDto, StorypointDto, TourDto } from '../../api/exploration-api-types';
import { StorypointAuthoring } from '../storypoint-authoring';
import {
  StorypointForm,
  StorypointFormValue,
  createStorypointForm,
  newStorypointModel,
} from '../storypoint-form/storypoint-form';

@Component({
  imports: [RouterLink, StorypointForm],
  selector: 'app-add-storypoint',
  styleUrl: './add-storypoint.scss',
  templateUrl: './add-storypoint.html',
})
export class AddStorypoint {
  private readonly storypointAuthoring = inject(StorypointAuthoring);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly keypointId = input.required<string>();

  // Only for the tour's name in the back link.
  protected readonly tour = httpResource<TourDto>(() => `/api/exploration/tours/mine/${this.id()}`);

  protected readonly keypoints = httpResource<KeypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/keypoints`,
  );

  protected readonly storypoints = httpResource<StorypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/storypoints`,
  );

  // False when the address names a keypoint that is not on the tour, so it cannot be chosen.
  protected readonly keypointExists = computed(
    () =>
      this.keypoints.hasValue() && this.keypoints.value().some((k) => k.id === this.keypointId()),
  );

  // The form starts with the keypoint from the address already chosen.
  private readonly model = linkedSignal(() => newStorypointModel(this.keypointId()));

  protected readonly fields = createStorypointForm(this.model);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async add(value: StorypointFormValue): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.storypointAuthoring.add(this.id(), value);
      await this.router.navigate(['/exploration/tour', this.id(), 'edit']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not add the storypoint.'));
    } finally {
      this.pending.set(false);
    }
  }
}
