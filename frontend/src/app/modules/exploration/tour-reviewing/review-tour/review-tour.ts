import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImageUpload } from '../../../../shared/ui/image-upload/image-upload';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourReviewDto } from '../../api/exploration-api-types';
import { TourReviewing } from '../tour-reviewing';

@Component({
  imports: [FormField, ImageUpload, ProtectedImage, RouterLink],
  selector: 'app-review-tour',
  styleUrl: './review-tour.scss',
  templateUrl: './review-tour.html',
})
export class ReviewTour {
  private readonly tourReviewing = inject(TourReviewing);
  private readonly router = inject(Router);

  // The tour's id, from the route.
  readonly id = input.required<string>();

  // The tourist's earlier review of the tour; the server answers 404 when there is none yet.
  protected readonly myReview = httpResource<TourReviewDto>(
    () => `/api/exploration/tour-reviews/mine/${this.id()}`,
  );

  protected readonly noReviewYet = computed(() => {
    const failure = this.myReview.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly existing = computed(() => (this.myReview.hasValue() ? this.myReview.value() : null));

  // The form starts with the earlier review when there is one: the model is recomputed when it arrives.
  private readonly model = linkedSignal(() => {
    const review = this.existing();
    return { rating: review?.rating ?? 5, comment: review?.comment ?? '' };
  });

  protected readonly form = form(this.model, (path) => {
    required(path.rating, { message: 'Ocena je obavezna.' });
    min(path.rating, 1, { message: 'Ocena je od 1 do 5.' });
    max(path.rating, 5, { message: 'Ocena je od 1 do 5.' });
    required(path.comment, { message: 'Komentar je obavezan.' });
  });

  // The images the review already shows and the tourist keeps; Remove takes one out.
  protected readonly keptImageIds = linkedSignal(() => this.existing()?.imageIds ?? []);
  // The images uploaded on this visit, as the upload component reports them.
  protected readonly uploadedImageIds = signal<string[]>([]);
  protected readonly imagesSending = signal(false);

  protected readonly uploadImage = (file: File) => this.tourReviewing.uploadImage(file);

  protected imageUrl(imageId: string): string {
    return `/api/exploration/tour-reviews/${this.existing()!.id}/images/${imageId}`;
  }

  protected removeImage(imageId: string): void {
    this.keptImageIds.update((ids) => ids.filter((id) => id !== imageId));
  }

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    // The button stays active, so a mistake shows its message instead of being sent.
    if (!this.form().valid()) {
      this.form.rating().markAsTouched();
      this.form.comment().markAsTouched();
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    const content = {
      rating: this.form.rating().value(),
      comment: this.form.comment().value(),
      imageIds: [...this.keptImageIds(), ...this.uploadedImageIds()],
    };
    try {
      const review = this.existing();
      if (review === null) {
        await this.tourReviewing.create({ tourId: this.id(), ...content });
      } else {
        await this.tourReviewing.update(review.id, content);
      }
      await this.router.navigate(['/exploration/purchased']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Recenziju nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }
}
