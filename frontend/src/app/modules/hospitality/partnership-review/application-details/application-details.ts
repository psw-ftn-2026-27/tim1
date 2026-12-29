import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, maxLength, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Map } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { PartnershipApplicationDto } from '../../api/hospitality-api-types';
import { STATUS_BADGES, STATUS_LABELS, VENUE_TYPE_LABELS } from '../../hospitality-labels';
import { PartnershipReview } from '../partnership-review';

@Component({
  imports: [FormField, Map, RouterLink],
  selector: 'app-application-details',
  styleUrl: './application-details.scss',
  templateUrl: './application-details.html',
})
export class ApplicationDetails {
  private readonly partnershipReview = inject(PartnershipReview);

  readonly id = input.required<string>();

  protected readonly venueTypeLabels = VENUE_TYPE_LABELS;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly statusBadges = STATUS_BADGES;

  protected readonly application = httpResource<PartnershipApplicationDto>(
    () => `/api/hospitality/applications/${this.id()}`,
  );

  // Izračunato, da mapa dobije nov niz samo kada se promeni prijava
  protected readonly pins = computed(() => {
    const application = this.application.value();
    return application ? [{ latitude: application.latitude, longitude: application.longitude }] : [];
  });

  protected readonly acceptForm = form(signal({ username: '' }), (path) => {
    validate(path.username, ({ value }) =>
      /^[A-Za-z0-9_.]{3,20}$/.test(value())
        ? null
        : { kind: 'username', message: 'Od 3 do 20 znakova: slova bez kvačica, cifre, donja crta i tačka.' },
    );
  });

  protected readonly rejectForm = form(signal({ reason: '' }), (path) => {
    required(path.reason, { message: 'Unesite obrazloženje.' });
    maxLength(path.reason, 1000, { message: 'Obrazloženje može imati najviše 1000 znakova.' });
  });

  protected readonly pending = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  protected async accept(event: Event): Promise<void> {
    event.preventDefault();
    await this.run(
      () => this.partnershipReview.accept(this.id(), { username: this.acceptForm.username().value() }),
      'Prijava je prihvaćena. Ugostitelju je poslat link za postavljanje lozinke.',
    );
  }

  protected async reject(event: Event): Promise<void> {
    event.preventDefault();
    await this.run(
      () => this.partnershipReview.reject(this.id(), { reason: this.rejectForm.reason().value() }),
      'Prijava je odbijena. Obrazloženje je poslato mejlom.',
    );
  }

  protected async resendInvitation(): Promise<void> {
    await this.run(
      () => this.partnershipReview.resendInvitation(this.id()),
      'Nov link je poslat. Raniji više ne važi.',
    );
  }

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleString('sr-Latn-RS', { dateStyle: 'medium', timeStyle: 'short' });
  }

  private async run(command: () => Promise<void>, success: string): Promise<void> {
    this.pending.set(true);
    this.message.set(null);
    this.error.set(null);
    try {
      await command();
      this.message.set(success);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Zahtev nije uspeo. Pokušajte ponovo.'));
    } finally {
      // I posle greške, jer je drugi administrator možda već obradio prijavu
      this.application.reload();
      this.pending.set(false);
    }
  }
}
