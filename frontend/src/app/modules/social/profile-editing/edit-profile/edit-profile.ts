import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { FormField, form, maxLength } from '@angular/forms/signals';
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

  protected readonly profile = httpResource<ProfileDto>(() => {
    const user = this.auth.user();
    return user === null ? undefined : `/api/social/profiles/${user.id}`;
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
      firstName: saved?.firstName ?? '',
      lastName: saved?.lastName ?? '',
      biography: saved?.biography ?? '',
    };
  });

  // The same limits the server checks; the fields do not accept more characters.
  protected readonly form = form(this.model, (path) => {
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

  protected async submit(event: Event, userId: string): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.profileEditing.edit({
        firstName: this.form.firstName().value(),
        lastName: this.form.lastName().value(),
        biography: this.form.biography().value(),
        // The same ID keeps the current picture, null removes it.
        pictureId: this.pictureId(),
      });
      this.userPictures.changed();
      await this.router.navigate(['/social/profiles', userId]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the profile.'));
    } finally {
      this.pending.set(false);
    }
  }
}
