import { Component, computed, input, output, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { ImageUpload } from '../../../../shared/ui/image-upload/image-upload';
import { Map as LocationMap, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { SaveQuestLocationStepDto } from '../../api/games-api-types';

export function createQuestStepForm() {
  return form(
    signal({ location: null as MapPin | null, task: '', textClue: '', photoId: null as string | null }),
    (path) => {
      required(path.location, { message: 'Select a hidden location on the map.' });
      required(path.task, { message: 'Enter a task.' });
    },
  );
}

@Component({
  selector: 'app-quest-step-form',
  imports: [FormField, ImageUpload, LocationMap, ProtectedImage],
  templateUrl: './quest-step-form.html',
  styleUrl: './quest-step-form.scss',
})
export class QuestStepForm {
  readonly fields = input.required<ReturnType<typeof createQuestStepForm>>();
  readonly upload = input.required<(file: File) => Promise<string>>();
  readonly photoBaseUrl = input.required<string>();
  readonly existingPhotoId = input<string | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly saveLabel = input.required<string>();
  readonly save = output<SaveQuestLocationStepDto>();
  readonly cancelled = output<void>();

  protected readonly sending = signal(false);
  protected readonly keepExistingPhoto = signal(true);
  protected readonly pins = computed<MapPin[]>(() => {
    const location = this.fields().location().value();
    return location ? [location] : [];
  });

  protected readonly canSave = computed(() => {
    const { location, task, textClue, photoId } = this.fields()().value();
    return location !== null && task.trim() !== '' && (textClue.trim() !== '' || photoId !== null);
  });

  protected selectPhoto(ids: string[]): void {
    const original = this.keepExistingPhoto() ? this.existingPhotoId() : null;
    this.fields().photoId().value.set(ids.at(-1) ?? original);
  }

  protected removeExistingPhoto(): void {
    this.keepExistingPhoto.set(false);
    this.fields().photoId().value.set(null);
  }

  protected submit(event: Event): void {
    event.preventDefault();
    if (this.pending() || this.sending() || !this.canSave()) return;
    const { location, task, textClue, photoId } = this.fields()().value();
    if (location === null) return;
    this.save.emit({
      ...location,
      task: task.trim(),
      textClue: textClue.trim() || null,
      photoId,
    });
  }
}
