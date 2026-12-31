import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeypointDto, LinkedVenueDto, PremiumVenueDto, TourDto } from '../../api/exploration-api-types';
import { KeypointAuthoring } from '../keypoint-authoring';
import { KeypointVenue } from '../keypoint-venue/keypoint-venue';
import {
  KeypointForm,
  KeypointFormModel,
  KeypointFormValue,
  createKeypointForm,
  emptyKeypointModel,
} from '../keypoint-form/keypoint-form';

@Component({
  imports: [KeypointForm, KeypointVenue, Map, ProtectedImage, RouterLink],
  selector: 'app-edit-keypoint',
  styleUrl: './edit-keypoint.scss',
  templateUrl: './edit-keypoint.html',
})
export class EditKeypoint {
  private readonly keypointAuthoring = inject(KeypointAuthoring);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly keypointId = input.required<string>();

  // Only for the tour's name in the back link.
  protected readonly tour = httpResource<TourDto>(() => `/api/exploration/tours/mine/${this.id()}`);

  protected readonly keypoint = httpResource<KeypointDto>(
    () => `/api/exploration/tours/${this.id()}/keypoints/${this.keypointId()}`,
  );

  protected readonly keypoints = httpResource<KeypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/keypoints`,
  );

  protected readonly pins = computed<MapPin[]>(() =>
    this.keypoints.hasValue()
      ? this.keypoints.value().map((k, index) => ({ ...k.location, kind: 'keypoint' as const, number: index + 1 }))
      : [],
  );

  protected readonly editedPinIndex = computed(() =>
    this.keypoints.hasValue()
      ? this.keypoints.value().findIndex((k) => k.id === this.keypointId())
      : -1,
  );

  // The page first shows the keypoint; Edit fills the form with its values.
  protected readonly editing = signal(false);

  // The walking route through the tour, shown next to the keypoint before editing.
  protected readonly routeRequest = computed(() => ({ points: this.pins(), mode: 'Walking' as const }));

  protected readonly imageUrl = computed(
    () => `/api/exploration/tours/${this.id()}/keypoints/${this.keypointId()}/image`,
  );

  // The form starts with the loaded keypoint: the model is recomputed from the resource when it arrives.
  private readonly model = linkedSignal<KeypointFormModel>(() => {
    const loaded = this.keypoint.hasValue() ? this.keypoint.value() : null;
    if (loaded === null) {
      return emptyKeypointModel();
    }
    return {
      name: loaded.name,
      description: loaded.description,
      secret: loaded.secret ?? '',
      publiclyVisible: loaded.publiclyVisible,
      location: loaded.location,
    };
  });

  protected readonly fields = createKeypointForm(this.model);
  protected readonly uploadImage = (file: File) => this.keypointAuthoring.uploadImage(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The linked venue; the server answers with no body when the keypoint is not linked.
  protected readonly linkedVenue = httpResource<LinkedVenueDto | null>(
    () => `/api/exploration/tours/${this.id()}/keypoints/${this.keypointId()}/venue`,
  );

  // The premium venues the Venue section offers when the author opens its list.
  protected readonly premiumVenues = httpResource<PremiumVenueDto[]>(
    () => `/api/exploration/tours/${this.id()}/premium-venues`,
  );

  protected readonly venuePending = signal(false);
  protected readonly venueError = signal<string | null>(null);

  protected async linkVenue(venueId: string): Promise<void> {
    this.venuePending.set(true);
    this.venueError.set(null);
    try {
      await this.keypointAuthoring.linkVenue(this.id(), this.keypointId(), { venueId });
      this.linkedVenue.reload();
    } catch (failure) {
      this.venueError.set(serverMessage(failure, 'Could not link the venue.'));
    } finally {
      this.venuePending.set(false);
    }
  }

  protected async unlinkVenue(): Promise<void> {
    this.venuePending.set(true);
    this.venueError.set(null);
    try {
      await this.keypointAuthoring.unlinkVenue(this.id(), this.keypointId());
      this.linkedVenue.reload();
    } catch (failure) {
      this.venueError.set(serverMessage(failure, 'Could not remove the venue link.'));
    } finally {
      this.venuePending.set(false);
    }
  }

  protected async update(value: KeypointFormValue): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.keypointAuthoring.update(this.id(), this.keypointId(), {
        name: value.name,
        description: value.description,
        imageId: value.imageId,
        secret: value.secret,
        location: value.location,
        lengthKm: value.lengthKm,
      });
      await this.router.navigate(['/exploration/tour', this.id(), 'edit']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the keypoint.'));
    } finally {
      this.pending.set(false);
    }
  }
}
