import { Component, input, output, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';

// Deo „Kapacitet“ na stranici „Moj objekat“. Stranica drži da li je forma otvorena i šalje komandu.
@Component({
  imports: [FormField],
  selector: 'app-venue-capacity',
  styleUrl: './venue-capacity.scss',
  templateUrl: './venue-capacity.html',
})
export class VenueCapacity {
  // Null kada vlasnik još nije uneo kapacitet.
  readonly capacity = input.required<number | null>();
  readonly editing = input(false);
  readonly error = input<string | null>(null);
  readonly pending = input(false);

  readonly editingChange = output<boolean>();
  readonly saved = output<number>();

  protected readonly capacityForm = form(signal({ hourlyCapacity: null as number | null }), (path) => {
    required(path.hourlyCapacity, { message: 'Unesite kapacitet.' });
    min(path.hourlyCapacity, 0, { message: 'Kapacitet ne može biti manji od 0.' });
  });

  // Forma se otvara popunjena trenutnim kapacitetom, ako postoji.
  protected open(): void {
    this.capacityForm().reset({ hourlyCapacity: this.capacity() });
    this.editingChange.emit(true);
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const { hourlyCapacity } = this.capacityForm().value();
    if (this.pending() || !this.capacityForm().valid() || hourlyCapacity === null) return;
    this.saved.emit(hourlyCapacity);
  }
}
