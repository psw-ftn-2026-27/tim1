import { Component, input, output, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';

// The sections that open under a leg: the form for its story, or the confirmation of its removal.
export type LegStorySection = 'form' | 'removal';

// One leg of the tour: the way to a keypoint, with its story. The page keeps which section is
// open, because only one can be open in the whole list.
@Component({
  imports: [FormField],
  selector: 'app-leg-story',
  styleUrl: './leg-story.scss',
  templateUrl: './leg-story.html',
})
export class LegStory {
  // The keypoint the leg leads to.
  readonly keypointId = input.required<string>();
  readonly legName = input.required<string>();
  readonly story = input.required<string | null>();
  // The legs of an archived tour are shown without buttons.
  readonly editable = input.required<boolean>();
  // Nothing is removed from a published tour that has buyers.
  readonly removable = input.required<boolean>();
  readonly section = input.required<LegStorySection | null>();
  readonly pending = input(false);
  // Why the server refused the last save.
  readonly error = input<string | null>(null);

  readonly sectionRequested = output<LegStorySection>();
  readonly save = output<string>();
  readonly remove = output<void>();
  readonly cancelled = output<void>();

  protected readonly form = form(signal({ story: '' }), (path) => {
    validate(path.story, ({ value }) =>
      value().trim() === '' ? { kind: 'empty', message: 'The story cannot be empty.' } : null,
    );
  });

  // The form is filled only here, so a refreshed list never overwrites what the author is typing.
  protected openForm(): void {
    this.form().reset({ story: this.story() ?? '' });
    this.sectionRequested.emit('form');
  }

  protected submit(event: Event): void {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form.story().markAsTouched();
      return;
    }
    if (!this.pending()) {
      this.save.emit(this.form.story().value());
    }
  }
}
