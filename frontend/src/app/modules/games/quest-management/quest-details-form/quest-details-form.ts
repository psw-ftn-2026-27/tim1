import { Component, input, output, signal } from '@angular/core';
import { form, FormField, required, validate } from '@angular/forms/signals';
import { SaveQuestDto } from '../../api/games-api-types';

export function createQuestDetailsForm() {
  return form(signal({ name: '', description: '' }), (path) => {
    required(path.name, { message: 'Enter a quest name.' });
    required(path.description, { message: 'Enter a short description.' });
    validate(path.name, ({ value }) =>
      value() && !value().trim() ? { kind: 'blank', message: 'Enter a quest name.' } : null,
    );
    validate(path.description, ({ value }) =>
      value() && !value().trim() ? { kind: 'blank', message: 'Enter a short description.' } : null,
    );
  });
}

@Component({
  selector: 'app-quest-details-form',
  imports: [FormField],
  templateUrl: './quest-details-form.html',
  styleUrl: './quest-details-form.scss',
})
export class QuestDetailsForm {
  readonly fields = input.required<ReturnType<typeof createQuestDetailsForm>>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly saveLabel = input.required<string>();
  readonly canCancel = input(false);
  readonly save = output<SaveQuestDto>();
  readonly cancelled = output<void>();

  protected submit(event: Event): void {
    event.preventDefault();
    if (this.pending() || !this.fields()().valid()) return;
    const { name, description } = this.fields()().value();
    this.save.emit({ name: name.trim(), description: description.trim() });
  }
}
