import { Component, input, output, signal } from '@angular/core';
import { form, FormField, min, max, required, validate } from '@angular/forms/signals';
import { SaveQuestDto } from '../../api/games-api-types';

export function createQuestDetailsForm() {
  return form(signal({ name: '', description: '', xpReward: 0 as number | null }), (path) => {
    required(path.name, { message: 'Enter a quest name.' });
    required(path.description, { message: 'Enter a short description.' });
    required(path.xpReward, { message: 'Enter an XP reward.' });
    min(path.xpReward, 0, { message: 'XP must be zero or greater.' });
    max(path.xpReward, 2_147_483_647, { message: 'XP exceeds the maximum allowed value.' });
    validate(path.xpReward, ({ value }) =>
      value() !== null && !Number.isInteger(value())
        ? { kind: 'integer', message: 'XP must be a whole number.' }
        : null,
    );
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
    const { name, description, xpReward } = this.fields()().value();
    if (xpReward === null) return;
    this.save.emit({ name: name.trim(), description: description.trim(), xpReward });
  }
}
