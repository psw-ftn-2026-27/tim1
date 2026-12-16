import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourDifficulty, TourSuggestionDto } from '../../api/exploration-api-types';
import { KeypointAuthoring } from '../../keypoint-authoring/keypoint-authoring';
import {
  KeypointForm,
  KeypointFormModel,
  KeypointFormValue,
  createKeypointForm,
  emptyKeypointModel,
} from '../../keypoint-authoring/keypoint-form/keypoint-form';
import { TourAuthoring } from '../tour-authoring';

@Component({
  imports: [FormField, KeypointForm, RouterLink],
  selector: 'app-create-tour-from-survey',
  styleUrl: './create-tour-from-survey.scss',
  templateUrl: './create-tour-from-survey.html',
})
export class CreateTourFromSurvey {
  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly keypointAuthoring = inject(KeypointAuthoring);
  private readonly router = inject(Router);

  // The survey's id, from the route.
  readonly surveyId = input.required<string>();

  // The server answers 204 with no body when there is no suggestion; the value is then null.
  protected readonly suggestion = httpResource<TourSuggestionDto | null>(
    () => `/api/exploration/tour-surveys/${this.surveyId()}/tour-suggestion`,
  );

  // The server calls the middle difficulty "Moderate"; the screen shows "Medium".
  protected readonly difficulties: { value: TourDifficulty; label: string }[] = [
    { value: 'Easy', label: 'Easy' },
    { value: 'Moderate', label: 'Medium' },
    { value: 'Hard', label: 'Hard' },
  ];

  // The forms start with the suggestion: the models are recomputed from the resource when it arrives.
  private readonly tourModel = linkedSignal(() => {
    const loaded = this.suggestion.hasValue() ? this.suggestion.value() : null;
    return {
      name: '',
      description: '',
      difficulty: (loaded?.difficulty ?? 'Easy') as TourDifficulty,
      tagInput: '',
      groupSizeMin: 1,
      groupSizeMax: 10,
    };
  });

  protected readonly form = form(this.tourModel, (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.description, { message: 'Description is required.' });
    required(path.groupSizeMin, { message: 'Minimum group size is required.' });
    min(path.groupSizeMin, 1, { message: 'Minimum group size must be at least 1.' });
    required(path.groupSizeMax, { message: 'Maximum group size is required.' });
    min(path.groupSizeMax, ({ valueOf }) => valueOf(path.groupSizeMin), {
      message: 'Must be at least the “From” value.',
    });
  });

  // A tour can be published only with a description this long (the server checks it on Publish).
  protected readonly descriptionNeeded = 100;

  protected readonly descriptionLength = computed(() => this.form.description().value().length);

  // The tags already added; the text still being typed lives in the form.
  protected readonly tags = linkedSignal<string[]>(() =>
    this.suggestion.hasValue() ? (this.suggestion.value()?.tags ?? []) : [],
  );

  // The first keypoint starts at the suggested location, so the map is centred on it.
  private readonly keypointModel = linkedSignal<KeypointFormModel>(() => {
    const loaded = this.suggestion.hasValue() ? this.suggestion.value() : null;
    return { ...emptyKeypointModel(), location: loaded?.location ?? null };
  });

  protected readonly keypointFields = createKeypointForm(this.keypointModel);
  protected readonly uploadImage = (file: File) => this.keypointAuthoring.uploadImage(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Enter adds the typed tag. The input is not a form submit, so Enter must do nothing else.
  protected addTag(event: Event): void {
    event.preventDefault();
    const tag = this.form.tagInput().value().trim();
    this.form.tagInput().value.set('');
    if (tag !== '' && !this.tags().includes(tag)) {
      this.tags.update((tags) => [...tags, tag]);
    }
  }

  protected removeTag(tag: string): void {
    this.tags.update((tags) => tags.filter((t) => t !== tag));
  }

  // The keypoint form's Save button saves the tour and its first keypoint together.
  protected async save(value: KeypointFormValue): Promise<void> {
    if (!this.form().valid()) {
      this.form.name().markAsTouched();
      this.form.description().markAsTouched();
      this.form.groupSizeMin().markAsTouched();
      this.form.groupSizeMax().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourAuthoring.createFromSurvey(this.surveyId(), {
        tour: {
          name: this.form.name().value(),
          description: this.form.description().value(),
          difficulty: this.form.difficulty().value(),
          tags: this.tags(),
          groupSize: {
            min: this.form.groupSizeMin().value(),
            max: this.form.groupSizeMax().value(),
          },
        },
        keypoint: {
          name: value.name,
          description: value.description,
          imageId: value.imageId,
          secret: value.secret,
          publiclyVisible: value.publiclyVisible,
          location: value.location,
          lengthKm: value.lengthKm,
        },
      });
      await this.router.navigate(['/exploration/mine']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the tour.'));
    } finally {
      this.pending.set(false);
    }
  }
}
