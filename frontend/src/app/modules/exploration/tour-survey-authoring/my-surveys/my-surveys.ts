import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourSurveyDto } from '../../api/exploration-api-types';
import { TourSurveyAuthoring } from '../tour-survey-authoring';

@Component({
  imports: [RouterLink],
  selector: 'app-my-surveys',
  styleUrl: './my-surveys.scss',
  templateUrl: './my-surveys.html',
})
export class MySurveys {
  private readonly tourSurveyAuthoring = inject(TourSurveyAuthoring);

  protected readonly surveys = httpResource<TourSurveyDto[]>(
    () => '/api/exploration/tour-surveys/mine',
  );

  // Sorted by name, A to Z, so the rows keep their place after a command.
  protected readonly sortedSurveys = computed(() =>
    [...(this.surveys.value() ?? [])].sort((a, b) => a.name.localeCompare(b.name)),
  );

  protected readonly pending = signal(false);
  // A failed Close, Open or Delete, shown above the table.
  protected readonly error = signal<string | null>(null);

  protected async close(id: string): Promise<void> {
    await this.run(() => this.tourSurveyAuthoring.close(id), 'Could not close the survey.');
  }

  protected async reopen(id: string): Promise<void> {
    await this.run(() => this.tourSurveyAuthoring.reopen(id), 'Could not open the survey.');
  }

  protected async delete(id: string): Promise<void> {
    await this.run(() => this.tourSurveyAuthoring.delete(id), 'Could not delete the survey.');
  }

  // The list is reloaded either way.
  private async run(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.surveys.reload();
      this.pending.set(false);
    }
  }
}
