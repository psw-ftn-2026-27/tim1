import { Component, inject, input, signal } from '@angular/core';
import { FormField, form, minLength, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Auth } from '../auth';

// Stranica na koju vodi link iz mejla za novu lozinku. Server odbija i neispravan link i
// lozinku koja ne ispunjava pravila, pa stranica prikazuje razlog koji je server vratio.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-reset-password',
  styleUrl: './reset-password.scss',
  templateUrl: './reset-password.html',
})
export class ResetPassword {
  protected readonly auth = inject(Auth);

  // Vrednosti iz adrese linka (?userId=…&token=…)
  readonly userId = input('');
  readonly token = input('');

  protected readonly form = form(signal({ password: '', repeated: '' }), (path) => {
    required(path.password, { message: 'Unesite novu lozinku.' });
    minLength(path.password, 6, { message: 'Lozinka mora imati bar 6 znakova.' });
    validate(path.repeated, ({ value, valueOf }) =>
      value() !== valueOf(path.password) ? { kind: 'mismatch', message: 'Lozinke se ne poklapaju.' } : null,
    );
  });

  protected readonly pending = signal(false);
  protected readonly changed = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.auth.resetPassword(this.userId(), this.token(), this.form.password().value());
      this.changed.set(true);
      // Oporavak potvrđuje i adresu, pa prijavljen korisnik odmah dobija nov token i baner nestaje
      if (this.auth.isLoggedIn()) {
        await this.auth.refreshToken();
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Zahtev nije poslat. Pokušajte ponovo.'));
    } finally {
      this.pending.set(false);
    }
  }
}
