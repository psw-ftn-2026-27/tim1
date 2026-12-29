import { Component, inject, input, signal } from '@angular/core';
import { FormField, form, minLength, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Auth } from '../auth';

// Stranica na koju vodi link iz mejla o prihvaćenoj saradnji. Ugostitelj ovde postavlja prvu
// lozinku, a server istim zahtevom potvrđuje njegovu adresu.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-accept-invitation',
  styleUrl: './accept-invitation.scss',
  templateUrl: './accept-invitation.html',
})
export class AcceptInvitation {
  private readonly auth = inject(Auth);

  // Vrednosti iz adrese linka (?userId=…&token=…)
  readonly userId = input('');
  readonly token = input('');

  protected readonly form = form(signal({ password: '', repeated: '' }), (path) => {
    required(path.password, { message: 'Unesite lozinku.' });
    minLength(path.password, 6, { message: 'Lozinka mora imati bar 6 znakova.' });
    validate(path.repeated, ({ value, valueOf }) =>
      value() !== valueOf(path.password) ? { kind: 'mismatch', message: 'Lozinke se ne poklapaju.' } : null,
    );
  });

  protected readonly pending = signal(false);
  protected readonly accepted = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.auth.acceptInvitation(this.userId(), this.token(), this.form.password().value());
      this.accepted.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Zahtev nije poslat. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
