import { Component, OnDestroy, computed, input, output, signal } from '@angular/core';
import { serverMessage } from '../../util/server-message';
import { UserAvatar } from '../user-avatar/user-avatar';

// The same limits as in image-upload. The client checks them only for a faster answer; the
// server checks everything again.
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

// Lets a user choose one picture of themselves, or remove it, and shows the result at once.
// Nothing changes on the server until the page saves the picture ID it heard from here.
@Component({
  imports: [UserAvatar],
  selector: 'app-avatar-upload',
  styleUrl: './avatar-upload.scss',
  templateUrl: './avatar-upload.html',
})
export class AvatarUpload implements OnDestroy {
  readonly userId = input.required<string>();
  // Whether the user has a saved picture, so there is something to remove.
  readonly hasPicture = input.required<boolean>();
  // The page's command: sends one file and returns the new image id.
  readonly upload = input.required<(file: File) => Promise<string>>();

  // The ID of the chosen picture, or null when the picture is removed.
  readonly pictureId = output<string | null>();
  readonly sending = output<boolean>();

  protected readonly accept = IMAGE_TYPES.join(',');
  protected readonly error = signal<string | null>(null);
  protected readonly removed = signal(false);

  // The picture on its way to the server, and the last one the server accepted.
  protected readonly sendingUrl = signal<string | null>(null);
  private readonly acceptedUrl = signal<string | null>(null);

  protected readonly previewUrl = computed(() => this.sendingUrl() ?? this.acceptedUrl());
  protected readonly canRemove = computed(
    () => this.acceptedUrl() !== null || (this.hasPicture() && !this.removed()),
  );

  protected async choose(event: Event): Promise<void> {
    const fileInput = event.target as HTMLInputElement;
    const file = fileInput.files?.[0];
    fileInput.value = '';
    if (file === undefined) {
      return;
    }

    this.error.set(this.check(file));
    if (this.error() !== null) {
      return;
    }

    const url = URL.createObjectURL(file);
    this.sendingUrl.set(url);
    this.sending.emit(true);
    try {
      const imageId = await this.upload()(file);
      this.revoke(this.acceptedUrl());
      this.acceptedUrl.set(url);
      this.removed.set(false);
      this.pictureId.emit(imageId);
    } catch (failure) {
      // The picture shown before this one comes back.
      this.revoke(url);
      this.error.set(serverMessage(failure, 'The picture could not be uploaded.'));
    } finally {
      this.sendingUrl.set(null);
      this.sending.emit(false);
    }
  }

  protected remove(): void {
    this.revoke(this.acceptedUrl());
    this.acceptedUrl.set(null);
    this.removed.set(true);
    this.error.set(null);
    this.pictureId.emit(null);
  }

  ngOnDestroy(): void {
    this.revoke(this.sendingUrl());
    this.revoke(this.acceptedUrl());
  }

  private check(file: File): string | null {
    if (!IMAGE_TYPES.includes(file.type)) {
      return 'Only JPEG, PNG and WebP images are accepted.';
    }
    if (file.size > MAX_IMAGE_BYTES) {
      return 'The image is larger than 5 MB.';
    }
    return null;
  }

  private revoke(url: string | null): void {
    if (url !== null) {
      URL.revokeObjectURL(url);
    }
  }
}
