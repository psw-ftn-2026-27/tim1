import { Component, input, linkedSignal, output } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { OwnedProductDto, PromotionDto, StartPromotionDto } from '../../api/payment-api-types';

// Period se zadaje i čita u UTC: dan iz <input type="date"> je UTC dan, pa akcija traje od
// njegove ponoći do kraja poslednjeg dana, isto u UTC. Tako ga i lista i katalog prikazuju.
// Prelazak celog modula na lokalnu zonu autora je odvojena tema.
function startOfDay(day: string): string {
  return new Date(`${day}T00:00:00Z`).toISOString();
}

function endOfDay(day: string): string {
  return new Date(`${day}T23:59:59Z`).toISOString();
}

// Trenutak sa servera je ISO tekst u UTC, pa je njegov dan prvih deset znakova
function dayOf(instant: string): string {
  return instant.slice(0, 10);
}

function currentDay(): string {
  return dayOf(new Date().toISOString());
}

// Forma radi sa danima, jer datumsko polje daje dan; prema spolja govori trenucima, pa
// stranicama ne treba ništa od prevođenja iznad. Nova akcija počinje od praznog dana, a
// akcija koja se menja od svojih dana: model se preračuna kada odgovor sa servera stigne.
export function createPromotionForm(saved: () => PromotionDto | null = () => null) {
  const today = currentDay();

  const model = linkedSignal(() => {
    const promotion = saved();
    return {
      productId: promotion?.productId ?? '',
      percent: promotion?.percent ?? 10,
      startsOn: promotion ? dayOf(promotion.startsAt) : '',
      endsOn: promotion ? dayOf(promotion.endsAt) : '',
    };
  });

  return form(model, (path) => {
    required(path.productId, { message: 'Choose a product.' });
    required(path.percent, { message: 'The discount percent is required.' });
    min(path.percent, 1, { message: 'The discount percent must be between 1 and 100.' });
    max(path.percent, 100, { message: 'The discount percent must be between 1 and 100.' });
    required(path.startsOn, { message: 'The first day is required.' });
    required(path.endsOn, { message: 'The last day is required.' });
    validate(path.endsOn, ({ value, valueOf }) => {
      if (!value()) {
        return null;
      }
      if (valueOf(path.startsOn) && value() < valueOf(path.startsOn)) {
        return { kind: 'order', message: 'The last day cannot be before the first day.' };
      }
      return value() < today
        ? { kind: 'past', message: 'The last day cannot be in the past.' }
        : null;
    });
  });
}

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-promotion-form',
  styleUrl: './promotion-form.scss',
  templateUrl: './promotion-form.html',
})
export class PromotionForm {
  readonly fields = input.required<ReturnType<typeof createPromotionForm>>();
  // Nova akcija dobija listu proizvoda i autor bira jedan; akcija koja se menja dobija ime
  // svog proizvoda, jer se proizvod posle ne menja
  readonly products = input<OwnedProductDto[] | null>(null);
  readonly productName = input<string | null>(null);
  readonly saveLabel = input.required<string>();
  readonly cancelLink = input.required<string>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<StartPromotionDto>();

  protected readonly today = currentDay();

  protected submit(event: Event): void {
    event.preventDefault();
    const state = this.fields()();
    if (this.pending() || !state.valid()) {
      return;
    }

    const { productId, percent, startsOn, endsOn } = state.value();
    this.save.emit({
      productId,
      percent,
      startsAt: startOfDay(startsOn),
      endsAt: endOfDay(endsOn),
    });
  }
}
