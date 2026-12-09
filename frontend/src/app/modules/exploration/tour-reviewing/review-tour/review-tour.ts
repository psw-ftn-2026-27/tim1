import { Component, inject, input, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourReviewing } from '../tour-reviewing';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-review-tour',
  styleUrl: './review-tour.scss',
  templateUrl: './review-tour.html',
})
export class ReviewTour {
  private readonly tourReviewing = inject(TourReviewing);
  private readonly router = inject(Router);

  // The tour's id, from the route.
  readonly id = input.required<string>();

  protected readonly form = form(
    signal({
      rating: 5,
      comment: '',
    }),
    (path) => {
      required(path.rating, { message: 'Ocena je obavezna.' });
      min(path.rating, 1, { message: 'Ocena je od 1 do 5.' });
      max(path.rating, 5, { message: 'Ocena je od 1 do 5.' });
      required(path.comment, { message: 'Komentar je obavezan.' });
    },
  );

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
    try {
      await this.tourReviewing.create({
        tourId: this.id(),
        rating: this.form.rating().value(),
        comment: this.form.comment().value(),
      });
      await this.router.navigate(['/exploration/purchased']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Recenziju nije moguće sačuvati.'));
    } finally {
      this.pending.set(false);
    }
  }
}
