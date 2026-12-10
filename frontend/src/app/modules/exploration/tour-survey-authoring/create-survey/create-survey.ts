import { Component, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourSurveyAuthoring } from '../tour-survey-authoring';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-survey',
  styleUrl: './create-survey.scss',
  templateUrl: './create-survey.html',
})
export class CreateSurvey {
  private readonly tourSurveyAuthoring = inject(TourSurveyAuthoring);
  private readonly router = inject(Router);

  protected readonly form = form(signal({ name: '', description: '' }), (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.description, { message: 'Description is required.' });
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    // The button stays active, so a mistake shows its message instead of being sent.
    if (!this.form().valid()) {
      this.form.name().markAsTouched();
      this.form.description().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourSurveyAuthoring.create({
        name: this.form.name().value(),
        description: this.form.description().value(),
      });
      await this.router.navigate(['/exploration/surveys']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the survey.'));
    } finally {
      this.pending.set(false);
    }
  }
}
