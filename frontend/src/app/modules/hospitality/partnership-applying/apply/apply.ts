import { Component, inject, signal } from '@angular/core';
import { FormField, email, form, maxLength, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { VenueType } from '../../api/hospitality-api-types';
import { VENUE_TYPE_LABELS } from '../../hospitality-labels';
import { PartnershipApplying } from '../partnership-applying';

interface ApplyModel {
  venueName: string;
  venueType: VenueType;
  address: string;
  location: MapPin | null;
  contactName: string;
  email: string;
  phone: string;
  message: string;
}

@Component({
  imports: [FormField, Map, RouterLink],
  selector: 'app-apply',
  styleUrl: './apply.scss',
  templateUrl: './apply.html',
})
export class Apply {
  private readonly partnershipApplying = inject(PartnershipApplying);

  protected readonly venueTypes: VenueType[] = ['Restaurant', 'Cafe', 'Accommodation', 'Other'];
  protected readonly venueTypeLabels = VENUE_TYPE_LABELS;
  // Mapa sama crta izabrani pin, pa nema drugih pinova za prikaz
  protected readonly noPins: readonly MapPin[] = [];

  private readonly model = signal<ApplyModel>({
    venueName: '',
    venueType: 'Restaurant',
    address: '',
    location: null,
    contactName: '',
    email: '',
    phone: '',
    message: '',
  });

  protected readonly form = form(this.model, (path) => {
    required(path.venueName, { message: 'Unesite naziv objekta.' });
    maxLength(path.venueName, 100, { message: 'Naziv može imati najviše 100 znakova.' });
    required(path.address, { message: 'Unesite adresu objekta.' });
    maxLength(path.address, 200, { message: 'Adresa može imati najviše 200 znakova.' });
    validate(path.location, ({ value }) =>
      value() === null ? { kind: 'location', message: 'Označite objekat klikom na mapu.' } : null,
    );
    required(path.contactName, { message: 'Unesite ime kontakt osobe.' });
    maxLength(path.contactName, 100, { message: 'Ime može imati najviše 100 znakova.' });
    required(path.email, { message: 'Unesite email adresu.' });
    email(path.email, { message: 'Unesite ispravnu email adresu.' });
    required(path.phone, { message: 'Unesite broj telefona.' });
    maxLength(path.phone, 30, { message: 'Telefon može imati najviše 30 znakova.' });
    maxLength(path.message, 1000, { message: 'Poruka može imati najviše 1000 znakova.' });
  });

  protected readonly pending = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  // Poslednja adresa koju je predložila mapa; po njoj se vidi da li je polje menjano ručno
  private suggestedAddress = '';

  protected pickLocation(pin: MapPin): void {
    this.form.location().value.set(pin);
  }

  // Predlog se upisuje samo dok korisnik nije uneo ili ispravio adresu
  protected suggestAddress(address: string): void {
    const field = this.form.address();
    if (field.value() === '' || field.value() === this.suggestedAddress) {
      field.value.set(address);
      this.suggestedAddress = address;
    }
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) {
      return;
    }
    if (!this.form().valid()) {
      this.showErrors();
      return;
    }

    this.pending.set(true);
    this.error.set(null);
    const { location, message, ...rest } = this.model();
    try {
      await this.partnershipApplying.submit({
        ...rest,
        latitude: location?.latitude ?? null,
        longitude: location?.longitude ?? null,
        message: message.trim() === '' ? null : message,
      });
      this.sent.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Prijava nije poslata. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }

  private showErrors(): void {
    this.form.venueName().markAsTouched();
    this.form.address().markAsTouched();
    this.form.location().markAsTouched();
    this.form.contactName().markAsTouched();
    this.form.email().markAsTouched();
    this.form.phone().markAsTouched();
    this.form.message().markAsTouched();
  }
}
