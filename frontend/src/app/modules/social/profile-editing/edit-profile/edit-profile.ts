import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { FormField, form, maxLength, pattern, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { AvatarUpload } from '../../../../shared/ui/avatar-upload/avatar-upload';
import { UserPictures } from '../../../../shared/ui/user-avatar/user-pictures';
import { serverMessage } from '../../../../shared/util/server-message';
import { ProfileDto } from '../../api/social-api-types';
import { ProfileEditing } from '../profile-editing';

@Component({
  imports: [AvatarUpload, FormField, RouterLink],
  selector: 'app-edit-profile',
  styleUrl: './edit-profile.scss',
  templateUrl: './edit-profile.html',
})
export class EditProfile {
  protected readonly auth = inject(Auth);
  private readonly profileEditing = inject(ProfileEditing);
  private readonly userPictures = inject(UserPictures);
  private readonly router = inject(Router);

  // A new token makes a new user object with the same ID. Reading only the ID keeps the profile
  // from loading again, which would empty the form while the page is still saving.
  private readonly userId = computed(() => this.auth.user()?.id);

  protected readonly profile = httpResource<ProfileDto>(() => {
    const userId = this.userId();
    return userId === undefined ? undefined : `/api/social/profiles/${userId}`;
  });

  // The server answers 404 when the account is not an explorer.
  protected readonly missing = computed(() => {
    const failure = this.profile.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  // The fields are filled from the saved profile when it arrives.
  private readonly model = linkedSignal(() => {
    const saved = this.profile.hasValue() ? this.profile.value() : null;
    return {
      username: saved?.displayName ?? '',
      firstName: saved?.firstName ?? '',
      lastName: saved?.lastName ?? '',
      biography: saved?.biography ?? '',
    };
  });

  // The same limits the server checks; the fields with maxLength do not accept more characters.
  protected readonly form = form(this.model, (path) => {
    required(path.username, { message: 'Username is required.' });
    pattern(path.username, /^[A-Za-z0-9_.]{3,20}$/, {
      message: 'Use 3 to 20 letters without diacritics, digits, underscores and dots.',
    });
    maxLength(path.firstName, 50);
    maxLength(path.lastName, 50);
    maxLength(path.biography, 150);
  });

  // The saved picture until the user chooses another one or removes it.
  protected readonly pictureId = linkedSignal(() =>
    this.profile.hasValue() ? this.profile.value().pictureId : null,
  );
  protected readonly uploading = signal(false);
  protected readonly uploadPicture = (file: File) => this.profileEditing.uploadPicture(file);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // The profile is saved, but the header still shows the old username.
  protected readonly loginNeeded = signal(false);

  protected async submit(event: Event, userId: string): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    this.loginNeeded.set(false);
    const username = this.form.username().value();
    try {
      await this.profileEditing.edit({
        username,
        firstName: this.form.firstName().value(),
        lastName: this.form.lastName().value(),
        biography: this.form.biography().value(),
        // The same ID keeps the current picture, null removes it.
        pictureId: this.pictureId(),
      });
      this.userPictures.changed();
      // The header shows the username from the token, so a changed one needs a new token. Its
      // failure is not a failed save, so it does not reach the message below.
      if (username !== this.profile.value()?.displayName) {
        try {
          await this.auth.refreshToken();
        } catch {
          this.loginNeeded.set(true);
          return;
        }
      }
      await this.router.navigate(['/social/profiles', userId]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the profile.'));
    } finally {
      this.pending.set(false);
    }
  }
}
