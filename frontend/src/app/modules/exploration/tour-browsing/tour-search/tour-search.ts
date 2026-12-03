import { Component, input, linkedSignal, output } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { TourDifficulty, TransportMode } from '../../api/exploration-api-types';

export type TourSortOrder =
  | 'Newest'
  | 'DifficultyAscending'
  | 'DifficultyDescending'
  | 'PriceAscending'
  | 'PriceDescending';

export interface TourCriteria {
  title: string;
  difficulties: TourDifficulty[];
  transports: TransportMode[];
  tags: string[];
  minPrice: number | null;
  maxPrice: number | null;
  sort: TourSortOrder;
}

@Component({
  imports: [FormField],
  selector: 'app-tour-search',
  styleUrl: './tour-search.scss',
  templateUrl: './tour-search.html',
})
export class TourSearch {
  // The applied criteria belong to the page. This component only shows them and reports changes.
  readonly criteria = input.required<TourCriteria>();
  readonly criteriaChange = output<TourCriteria>();

  // Only the text being typed lives here. The title is only sent once Enter is pressed.
  // When the applied criteria change (for example "Reset all"), the field shows the applied title again.
  private readonly model = linkedSignal(() => ({
    title: this.criteria().title,
    tagInput: '',
    minPriceInput: this.criteria().minPrice === null ? '' : String(this.criteria().minPrice),
    maxPriceInput: this.criteria().maxPrice === null ? '' : String(this.criteria().maxPrice),
  }));

  // The message under the price fields. It disappears when the applied criteria change.
  protected readonly priceError = linkedSignal<string | null>(() => {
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
    this.criteriaChange.emit({ ...this.criteria(), title: this.model().title.trim() });
  }

  // An empty field means no limit. An invalid range shows a message and sends nothing.
  protected applyPrice(): void {
    const min = this.parsePrice(this.model().minPriceInput);
    const max = this.parsePrice(this.model().maxPriceInput);
    if (this.isPriceRangeValid(min, max)) {
      this.criteriaChange.emit({ ...this.criteria(), minPrice: min, maxPrice: max });
    }
  }

  // The "Search" button: the same as Enter, for the name and the price range together.
  protected applySearch(): void {
    const min = this.parsePrice(this.model().minPriceInput);
    const max = this.parsePrice(this.model().maxPriceInput);
    if (this.isPriceRangeValid(min, max)) {
      this.criteriaChange.emit({
        ...this.criteria(),
        title: this.model().title.trim(),
        minPrice: min,
        maxPrice: max,
      });
    }
  }

  protected addTag(): void {
    const tag = this.model().tagInput.trim();
    const tags = this.criteria().tags;
    this.model.update((m) => ({ ...m, tagInput: '' }));
    if (tag !== '' && !tags.includes(tag)) {
      this.criteriaChange.emit({ ...this.criteria(), tags: [...tags, tag] });
    }
  }

  protected removeTag(tag: string): void {
    const tags = this.criteria().tags.filter((t) => t !== tag);
    this.criteriaChange.emit({ ...this.criteria(), tags });
  }

  protected toggleDifficulty(difficulty: TourDifficulty): void {
    const difficulties = this.toggled(this.criteria().difficulties, difficulty);
    this.criteriaChange.emit({ ...this.criteria(), difficulties, sort: 'Newest' });
  }

  protected toggleTransport(transport: TransportMode): void {
    const transports = this.toggled(this.criteria().transports, transport);
    this.criteriaChange.emit({ ...this.criteria(), transports });
  }

  // "All" is not a value, it only removes the filter.
  protected clearDifficulties(): void {
    this.criteriaChange.emit({ ...this.criteria(), difficulties: [] });
  }

  protected clearFilters(): void {
    this.criteriaChange.emit({
      title: '',
      difficulties: [],
      transports: [],
      tags: [],
      minPrice: null,
      maxPrice: null,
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

  // Empty text is null (no limit); text that is not a number is NaN.
  private parsePrice(text: string): number | null {
    const trimmed = text.trim();
    return trimmed === '' ? null : Number(trimmed);
  }

  private toggled<T>(values: T[], value: T): T[] {
    return values.includes(value) ? values.filter((v) => v !== value) : [...values, value];
  }
}
