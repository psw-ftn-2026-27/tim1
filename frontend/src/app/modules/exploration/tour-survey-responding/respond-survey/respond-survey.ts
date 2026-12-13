import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  RespondableTourSurveyDto,
  TourDifficulty,
  TourSurveyResponseDto,
  TransportMode,
} from '../../api/exploration-api-types';
import { TourSurveyResponding } from '../tour-survey-responding';

@Component({
  imports: [FormField, Map, RouterLink],
  selector: 'app-respond-survey',
  styleUrl: './respond-survey.scss',
  templateUrl: './respond-survey.html',
})
export class RespondSurvey {
  private readonly tourSurveyResponding = inject(TourSurveyResponding);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly survey = httpResource<RespondableTourSurveyDto>(
    () => `/api/exploration/tour-surveys/${this.id()}/respondable`,
  );

  // The saved answer, or null when the tourist has not answered yet.
  protected readonly response = computed(() =>
    this.survey.hasValue() ? this.survey.value().response : null,
  );

  // The form starts with the saved answer, once it is loaded.
  private readonly model = linkedSignal(() => {
    const response = this.response();
    return {
      easy: response?.difficulties.includes('Easy') ?? false,
      moderate: response?.difficulties.includes('Moderate') ?? false,
      hard: response?.difficulties.includes('Hard') ?? false,
      tagInput: '',
      transport: response?.transport ?? '',
      location: response?.location ?? (null as MapPin | null),
    };
  });

  protected readonly form = form(this.model, (path) => {
    validate(path.location, ({ value }) =>
      value() === null ? { kind: 'location', message: 'Click the map to choose a location.' } : null,
    );
  });

  // The tags already added; the text still being typed lives in the form.
  protected readonly tags = linkedSignal<string[]>(() => this.response()?.tags ?? []);

  // "Difficulty" and "Tags" are checked on submit and shown after the first attempt.
  protected readonly submitted = signal(false);
  protected readonly noDifficulty = computed(() => {
    const model = this.model();
    return !model.easy && !model.moderate && !model.hard;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly pins = computed<MapPin[]>(() => {
    const location = this.model().location;
    return location === null ? [] : [location];
  });

  protected pickLocation(pin: MapPin): void {
    this.form.location().value.set(pin);
  }

  // Enter adds the typed tag. The input is inside the form, so Enter must not submit it.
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

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.submitted.set(true);
    this.form.location().markAsTouched();
    const location = this.model().location;
    if (this.noDifficulty() || this.tags().length === 0 || location === null) {
      return;
    }
    const model = this.model();
    const difficulties: TourDifficulty[] = [];
    if (model.easy) {
      difficulties.push('Easy');
    }
    if (model.moderate) {
      difficulties.push('Moderate');
    }
    if (model.hard) {
      difficulties.push('Hard');
    }
    const dto: TourSurveyResponseDto = {
      difficulties,
      tags: this.tags(),
      location: { latitude: location.latitude, longitude: location.longitude },
      transport: model.transport === '' ? null : (model.transport as TransportMode),
    };
    const answered = this.response() !== null;
    await this.run(
      () =>
        answered
          ? this.tourSurveyResponding.changeResponse(this.id(), dto)
          : this.tourSurveyResponding.addResponse(this.id(), dto),
      answered ? 'Could not change the answer.' : 'Could not save the answer.',
    );
  }

  protected async delete(): Promise<void> {
    await this.run(
      () => this.tourSurveyResponding.deleteResponse(this.id()),
      'Could not delete the answer.',
    );
  }

  // After a success the tourist goes back to the list, which loads again on its own.
  private async run(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
      await this.router.navigate(['/exploration/surveys/published']);
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
    }
  }
}
