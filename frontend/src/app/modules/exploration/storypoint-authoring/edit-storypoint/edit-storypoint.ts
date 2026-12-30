import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeypointDto, StorypointDto, TourDto } from '../../api/exploration-api-types';
import { StorypointAuthoring } from '../storypoint-authoring';
import {
  StorypointForm,
  StorypointFormModel,
  StorypointFormValue,
  createStorypointForm,
  newStorypointModel,
} from '../storypoint-form/storypoint-form';

@Component({
  imports: [RouterLink, StorypointForm],
  selector: 'app-edit-storypoint',
  styleUrl: './edit-storypoint.scss',
  templateUrl: './edit-storypoint.html',
})
export class EditStorypoint {
  private readonly storypointAuthoring = inject(StorypointAuthoring);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly storypointId = input.required<string>();

  // Only for the tour's name in the back link.
  protected readonly tour = httpResource<TourDto>(() => `/api/exploration/tours/mine/${this.id()}`);

  protected readonly keypoints = httpResource<KeypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/keypoints`,
  );

  protected readonly storypoints = httpResource<StorypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/storypoints`,
  );

  // The edited storypoint is found in the list; null when it is not there.
  protected readonly storypoint = computed<StorypointDto | null>(() =>
    this.storypoints.hasValue()
      ? (this.storypoints.value().find((s) => s.id === this.storypointId()) ?? null)
      : null,
  );

  protected readonly otherStorypoints = computed<StorypointDto[]>(() =>
    this.storypoints.hasValue()
      ? this.storypoints.value().filter((s) => s.id !== this.storypointId())
      : [],
  );

  // The form starts with the loaded storypoint: the model is recomputed from the list when it arrives.
  private readonly model = linkedSignal<StorypointFormModel>(() => {
    const loaded = this.storypoint();
    if (loaded === null) {
      return newStorypointModel('');
    }
    return {
      keypointId: loaded.keypointId,
      kind: loaded.kind,
      name: loaded.name,
      story: loaded.story,
      location: loaded.location,
      radiusMeters: loaded.radiusMeters,
    };
  });

  protected readonly fields = createStorypointForm(this.model);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async update(value: StorypointFormValue): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.storypointAuthoring.update(this.id(), this.storypointId(), value);
      await this.router.navigate(['/exploration/tour', this.id(), 'edit']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the storypoint.'));
    } finally {
      this.pending.set(false);
    }
  }
}
