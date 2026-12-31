import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImageUpload } from '../../../../shared/ui/image-upload/image-upload';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import { DishLabel, KitchenKind } from '../../api/games-api-types';
import {
  DISH_LABEL_NAMES,
  KITCHEN_KIND_NAMES,
} from '../../secret-restaurant/place-picker/place-picker';
import { FoodPlaceManagement } from '../food-place-management';

@Component({
  imports: [FormField, ImageUpload, Map, ProtectedImage, RouterLink],
  selector: 'app-create-food-place',
  styleUrl: './create-food-place.scss',
  templateUrl: './create-food-place.html',
})
export class CreateFoodPlace {
  private readonly foodPlaceManagement = inject(FoodPlaceManagement);
  private readonly router = inject(Router);

  protected readonly fields = form(
    signal({
      name: '',
      kind: '' as KitchenKind | '',
      dishName: '',
      dishDescription: '',
      labels: [] as DishLabel[],
      location: null as MapPin | null,
      photoId: null as string | null,
    }),
    (path) => {
      required(path.name, { message: 'Upiši naziv mesta.' });
      required(path.kind, { message: 'Izaberi vrstu kuhinje.' });
      required(path.dishName, { message: 'Upiši naziv jela.' });
      required(path.dishDescription, { message: 'Opiši jelo jednom rečenicom.' });
      validate(path.labels, ({ value }) =>
        value().length < 2 || value().length > 3
          ? { kind: 'labelCount', message: 'Izaberi dve ili tri oznake.' }
          : null,
      );
      required(path.location, { message: 'Postavi mesto na mapu.' });
      required(path.photoId, { message: 'Dodaj fotografiju jela.' });
    },
  );

  protected readonly kinds = Object.entries(KITCHEN_KIND_NAMES);
  protected readonly labels = Object.keys(DISH_LABEL_NAMES) as DishLabel[];
  protected readonly labelNames = DISH_LABEL_NAMES;

  protected readonly pins = computed<MapPin[]>(() => {
    const location = this.fields.location().value();
    return location ? [location] : [];
  });

  // The shared upload component runs this command for the chosen photo.
  protected readonly uploadImage = (file: File) => this.foodPlaceManagement.uploadImage(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected toggle(label: DishLabel): void {
    const field = this.fields.labels();
    field.value.update((labels) =>
      labels.includes(label) ? labels.filter((other) => other !== label) : [...labels, label],
    );
    field.markAsTouched();
  }

  protected async create(event: Event): Promise<void> {
    event.preventDefault();
    const state = this.fields();
    if (!state.valid()) {
      state.markAsTouched();
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    try {
      // The form is valid, so the kind, the location and the photo are set.
      const { kind, location, photoId, ...rest } = state.value();
      await this.foodPlaceManagement.create({
        ...rest,
        kind: kind as KitchenKind,
        location: location!,
        photoId: photoId!,
      });
      await this.router.navigate(['/games/food-places']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Mesto nije sačuvano.'));
    } finally {
      this.pending.set(false);
    }
  }
}
