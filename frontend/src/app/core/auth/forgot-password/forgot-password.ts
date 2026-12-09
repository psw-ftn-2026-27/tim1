import { Component, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../auth';

// Zahtev za link za novu lozinku. Odgovor je isti bez obzira na to da li nalog postoji,
// pa stranica nikome ne otkriva ko je registrovan.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-forgot-password',
  styleUrl: './forgot-password.scss',
  templateUrl: './forgot-password.html',
})
export class ForgotPassword {
  private readonly auth = inject(Auth);

  protected readonly form = form(signal({ email: '' }), (path) => {
    required(path.email, { message: 'Unesite email adresu.' });
    email(path.email, { message: 'Unesite ispravnu email adresu.' });
  });

  protected readonly pending = signal(false);
  protected readonly sentTo = signal<string | null>(null);
  protected readonly failed = signal(false);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.failed.set(false);
    try {
      const address = this.form.email().value();
      await this.auth.forgotPassword(address);
      this.sentTo.set(address);
    } catch {
      this.failed.set(true);
    } finally {
      this.pending.set(false);
    }
  }
}
