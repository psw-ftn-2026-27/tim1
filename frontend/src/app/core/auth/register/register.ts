import { Component, inject, signal } from '@angular/core';
import { FormField, email, form, minLength, pattern, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Auth } from '../auth';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-register',
  styleUrl: './register.scss',
  templateUrl: './register.html',
})
export class Register {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  protected readonly form = form(signal({ username: '', email: '', password: '' }), (path) => {
    required(path.username, { message: 'Username is required.' });
    // Isto pravilo proverava i server: 3 do 20 slova bez dijakritika, cifara, _ i .
    pattern(path.username, /^[A-Za-z0-9_.]{3,20}$/, {
      message: 'Use 3 to 20 letters without diacritics, digits, underscores and dots.',
    });
    required(path.email, { message: 'Email is required.' });
    email(path.email, { message: 'Enter a valid email address.' });
    required(path.password, { message: 'Password is required.' });
    minLength(path.password, 6, { message: 'Password must be at least 6 characters.' });
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.auth.register(
        this.form.username().value(),
        this.form.email().value(),
        this.form.password().value(),
      );
      await this.router.navigate(['/']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Registration failed. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
