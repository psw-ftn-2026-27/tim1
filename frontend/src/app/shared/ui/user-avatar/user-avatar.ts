import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { avatarLandscape } from './avatar-landscape';
import { UserPictures } from './user-pictures';

// Shows the picture of a user, or the icon generated from the user ID while the picture is
// loading, when there is none and when it cannot be read. Any module may use it with only an
// ID. It reads the picture itself, like protected-image; both this and the address in another
// module are the documented exceptions in frontend/AGENTS.md.
@Component({
  selector: 'app-user-avatar',
  styleUrl: './user-avatar.scss',
  templateUrl: './user-avatar.html',
})
export class UserAvatar {
  private readonly userPictures = inject(UserPictures);

  readonly userId = input.required<string>();
  // False shows the generated icon even when the user has a picture.
  readonly showPicture = input(true);

  // The version makes the address new after a change, so the picture is read again.
  private readonly picture = httpResource.blob(() =>
    this.showPicture()
      ? `/api/social/profiles/${this.userId()}/picture?version=${this.userPictures.version()}`
      : undefined,
  );

  protected readonly landscape = computed(() => avatarLandscape(this.userId()));
  protected readonly url = signal<string | null>(null);

  constructor() {
    // Reason: an object URL is a browser resource outside the component tree; it is created
    // when the picture arrives and revoked when it changes or the component is destroyed.
    effect((onCleanup) => {
      // A user without a picture gets an empty answer (204).
      const picture = this.picture.hasValue() ? this.picture.value() : null;
      if (picture === null || picture.size === 0) {
        this.url.set(null);
        return;
      }
      const url = URL.createObjectURL(picture);
      this.url.set(url);
      onCleanup(() => URL.revokeObjectURL(url));
    });
  }
}
