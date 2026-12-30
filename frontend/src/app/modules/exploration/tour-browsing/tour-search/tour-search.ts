import { Component, input, linkedSignal, output } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { TourDifficulty, TourSortOrder, TransportMode } from '../../api/exploration-api-types';

export interface TourCriteria {
  title: string;
  difficulties: TourDifficulty[];
  transports: TransportMode[];
  tags: string[];
  minPrice: number | null;
  maxPrice: number | null;
  minLength: number | null;
  maxLength: number | null;
  // The visit time: a "yyyy-MM-dd" day and an "HH:mm" departure, both empty for no filter.
  visitDate: string;
  visitDeparture: string;
  visitTransport: TransportMode | null;
  sort: TourSortOrder;
}

@Component({
  imports: [FormField],
  selector: 'app-tour-search',
  styleUrl: './tour-search.scss',
  templateUrl: './tour-search.html',
})
export class TourSearch {
  // The applied criteria belong to the page. This component shows them and reports changes.
  readonly criteria = input.required<TourCriteria>();
  readonly criteriaChange = output<TourCriteria>();
  // On: every change is reported at once (the tour list). Off: only the "Search" button reports (the map page).
  readonly instant = input(true);

  // The criteria the form shows. They follow the applied criteria, and with "instant" off they also
  // hold the changes made since the last "Search".
  protected readonly current = linkedSignal(() => this.criteria());

  // Only the text being typed lives here. The title is only sent once Enter is pressed.
  // When the applied criteria change (for example "Reset all"), the field shows the applied title again.
  private readonly model = linkedSignal(() => ({
    title: this.criteria().title,
    tagInput: '',
    minPriceInput: this.criteria().minPrice === null ? '' : String(this.criteria().minPrice),
    maxPriceInput: this.criteria().maxPrice === null ? '' : String(this.criteria().maxPrice),
    minLengthInput: this.criteria().minLength === null ? '' : String(this.criteria().minLength),
    maxLengthInput: this.criteria().maxLength === null ? '' : String(this.criteria().maxLength),
    visitDateInput: this.criteria().visitDate,
    visitDepartureInput: this.criteria().visitDeparture,
  }));

  // The message under the price fields. It disappears when the applied criteria change.
  protected readonly priceError = linkedSignal<string | null>(() => {
    this.criteria();
    return null;
  });

  // The message under the length fields, like the one under the price fields.
  protected readonly lengthError = linkedSignal<string | null>(() => {
    this.criteria();
    return null;
  });

  // The message under the visit time fields, like the one under the price fields.
  protected readonly visitError = linkedSignal<string | null>(() => {
    this.criteria();
    return null;
  });

  protected readonly form = form(this.model);

  // The server calls the middle difficulty "Moderate"; the screen shows "Medium".
  protected readonly difficulties: { value: TourDifficulty; label: string }[] = [
    { value: 'Easy', label: 'Easy' },
    { value: 'Moderate', label: 'Medium' },
    { value: 'Hard', label: 'Hard' },
  ];
  protected readonly transports: TransportMode[] = ['Walking', 'Bicycle', 'Car'];

  protected applyTitle(): void {
    this.change({ ...this.current(), title: this.model().title.trim() });
  }

  // An empty field means no limit. An invalid range shows a message and sends nothing.
  protected applyPrice(): void {
    const min = this.parseNumber(this.model().minPriceInput);
    const max = this.parseNumber(this.model().maxPriceInput);
    if (this.isPriceRangeValid(min, max)) {
      this.change({ ...this.current(), minPrice: min, maxPrice: max });
    }
  }

  // The length in kilometres, the same way as the price.
  protected applyLength(): void {
    const min = this.parseNumber(this.model().minLengthInput);
    const max = this.parseNumber(this.model().maxLengthInput);
    if (this.isLengthRangeValid(min, max)) {
      this.change({ ...this.current(), minLength: min, maxLength: max });
    }
  }

  // Both fields or neither; the list then keeps only the tours that can be done in full at that time.
  protected applyVisit(): void {
    const { visitDateInput, visitDepartureInput } = this.model();
    if (this.isVisitValid(visitDateInput, visitDepartureInput)) {
      this.change({
        ...this.current(),
        visitDate: visitDateInput,
        visitDeparture: visitDepartureInput,
      });
    }
  }

  // Null is "Any": each tour is planned for walking, or for the first transport it has measured.
  protected setVisitTransport(transport: TransportMode | null): void {
    this.change({ ...this.current(), visitTransport: transport });
  }

  // The "Search" button: reports the name, the ranges and the visit time together, in both modes.
  protected applySearch(): void {
    const minPrice = this.parseNumber(this.model().minPriceInput);
    const maxPrice = this.parseNumber(this.model().maxPriceInput);
    const minLength = this.parseNumber(this.model().minLengthInput);
    const maxLength = this.parseNumber(this.model().maxLengthInput);
    const { visitDateInput, visitDepartureInput } = this.model();
    const priceValid = this.isPriceRangeValid(minPrice, maxPrice);
    const lengthValid = this.isLengthRangeValid(minLength, maxLength);
    const visitValid = this.isVisitValid(visitDateInput, visitDepartureInput);
    if (priceValid && lengthValid && visitValid) {
      this.criteriaChange.emit({
        ...this.current(),
        title: this.model().title.trim(),
        minPrice,
        maxPrice,
        minLength,
        maxLength,
        visitDate: visitDateInput,
        visitDeparture: visitDepartureInput,
      });
    }
  }

  protected addTag(): void {
    const tag = this.model().tagInput.trim();
    const tags = this.current().tags;
    this.model.update((m) => ({ ...m, tagInput: '' }));
    if (tag !== '' && !tags.includes(tag)) {
      this.change({ ...this.current(), tags: [...tags, tag] });
    }
  }

  protected removeTag(tag: string): void {
    const tags = this.current().tags.filter((t) => t !== tag);
    this.change({ ...this.current(), tags });
  }

  protected toggleDifficulty(difficulty: TourDifficulty): void {
    const difficulties = this.toggled(this.current().difficulties, difficulty);
    this.change({ ...this.current(), difficulties, sort: 'Newest' });
  }

  protected toggleTransport(transport: TransportMode): void {
    const transports = this.toggled(this.current().transports, transport);
    this.change({ ...this.current(), transports });
  }

  // "All" is not a value, it only removes the filter.
  protected clearDifficulties(): void {
    this.change({ ...this.current(), difficulties: [] });
  }

  protected clearFilters(): void {
    // With "instant" off nothing reaches the page, so the typed text and the messages are cleared here.
    if (!this.instant()) {
      this.model.set({
        title: '',
        tagInput: '',
        minPriceInput: '',
        maxPriceInput: '',
        minLengthInput: '',
        maxLengthInput: '',
        visitDateInput: '',
        visitDepartureInput: '',
      });
      this.priceError.set(null);
      this.lengthError.set(null);
      this.visitError.set(null);
    }
    this.change({
      title: '',
      difficulties: [],
      transports: [],
      tags: [],
      minPrice: null,
      maxPrice: null,
      minLength: null,
      maxLength: null,
      visitDate: '',
      visitDeparture: '',
      visitTransport: null,
      sort: 'Newest',
    });
  }

  // Shows the message under the price fields when the range is not valid.
  private isPriceRangeValid(min: number | null, max: number | null): boolean {
    let message: string | null = null;
    if (Number.isNaN(min) || Number.isNaN(max)) {
      message = 'Enter the price as a number.';
    } else if ((min !== null && min < 0) || (max !== null && max < 0)) {
      message = 'The price cannot be negative.';
    } else if (min !== null && max !== null && min > max) {
      message = 'The lowest price cannot be higher than the highest price.';
    }
    this.priceError.set(message);
    return message === null;
  }

  // Shows the message under the length fields when the range is not valid.
  private isLengthRangeValid(min: number | null, max: number | null): boolean {
    let message: string | null = null;
    if (Number.isNaN(min) || Number.isNaN(max)) {
      message = 'Enter the length as a number.';
    } else if ((min !== null && min < 0) || (max !== null && max < 0)) {
      message = 'The length cannot be negative.';
    } else if (min !== null && max !== null && min > max) {
      message = 'The shortest length cannot be longer than the longest length.';
    }
    this.lengthError.set(message);
    return message === null;
  }

  // Shows the message under the visit time fields when only one of them is filled.
  private isVisitValid(date: string, departure: string): boolean {
    const message =
      (date === '') !== (departure === '') ? 'Enter both the day and the departure time.' : null;
    this.visitError.set(message);
    return message === null;
  }

  // Empty text is null (no limit); text that is not a number is NaN.
  private parseNumber(text: string): number | null {
    const trimmed = text.trim();
    return trimmed === '' ? null : Number(trimmed);
  }

  // With "instant" on, a change goes straight to the page; with it off, it waits here for "Search".
  private change(criteria: TourCriteria): void {
    if (this.instant()) {
      this.criteriaChange.emit(criteria);
    } else {
      this.current.set(criteria);
    }
  }

  private toggled<T>(values: T[], value: T): T[] {
    return values.includes(value) ? values.filter((v) => v !== value) : [...values, value];
  }
}
