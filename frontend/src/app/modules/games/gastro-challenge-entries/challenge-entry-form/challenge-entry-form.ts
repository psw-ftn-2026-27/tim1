import { Component, input, linkedSignal, output, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { ImageUpload } from '../../../../shared/ui/image-upload/image-upload';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { EnteredDishDto, SaveEntryDto } from '../../api/games-api-types';

// A new entry starts empty and an existing one from its saved details: the model is
// recomputed when they arrive from the server.
export function createChallengeEntryForm(saved: () => EnteredDishDto | null = () => null) {
  const model = linkedSignal(() => {
    const entry = saved();
    return {
      dishName: entry?.dishName ?? '',
      description: entry?.description ?? '',
      // Null while the input is empty.
      price: entry?.price ?? null,
      // The photo the entry already has; a newly uploaded one replaces it.
      savedImageId: entry?.imageId ?? null,
      uploadedImageIds: [] as string[],
    };
  });

  return form(model, (path) => {
    required(path.dishName, { message: 'Unesi naziv jela.' });
    validate(path.dishName, ({ value }) =>
      value() && !value().trim() ? { kind: 'blank', message: 'Unesi naziv jela.' } : null,
    );
    required(path.description, { message: 'Unesi kratak opis jela.' });
    validate(path.description, ({ value }) =>
      value() && !value().trim() ? { kind: 'blank', message: 'Unesi kratak opis jela.' } : null,
    );
    required(path.price, { message: 'Unesi cenu.' });
    validate(path.price, ({ value }) => {
      const price = value();
      return price !== null && price <= 0
        ? { kind: 'notPositive', message: 'Cena mora da bude veća od nule.' }
        : null;
    });
    validate(path.uploadedImageIds, ({ value, valueOf }) => {
      if (value().length > 1) {
        return { kind: 'tooMany', message: 'Prijava ima samo jednu sliku. Ukloni ostale.' };
      }
      return value().length === 0 && valueOf(path.savedImageId) === null
        ? { kind: 'noImage', message: 'Dodaj sliku jela.' }
        : null;
    });
  });
}

@Component({
  imports: [FormField, ImageUpload, ProtectedImage, RouterLink],
  selector: 'app-challenge-entry-form',
  styleUrl: './challenge-entry-form.scss',
  templateUrl: './challenge-entry-form.html',
})
export class ChallengeEntryForm {
  readonly fields = input.required<ReturnType<typeof createChallengeEntryForm>>();
  readonly challengeId = input.required<string>();
  // The page's command: sends one photo and returns the new image id.
  readonly upload = input.required<(file: File) => Promise<string>>();
  readonly saveLabel = input.required<string>();
  readonly pendingLabel = input.required<string>();
  readonly pending = input(false);
  readonly save = output<SaveEntryDto>();

  protected readonly imageSending = signal(false);

  protected submit(event: Event): void {
    event.preventDefault();
    const state = this.fields()();
    if (this.pending() || this.imageSending() || !state.valid()) {
      return;
    }

    // The form is valid, so the price is set and there is a new or a saved photo.
    const { dishName, description, price, savedImageId, uploadedImageIds } = state.value();
    this.save.emit({
      dishName,
      description,
      price: price!,
      imageId: uploadedImageIds[0] ?? savedImageId!,
    });
  }
}
