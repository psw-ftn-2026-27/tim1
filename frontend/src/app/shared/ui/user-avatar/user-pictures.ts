import { Injectable, signal } from '@angular/core';

// Tells the avatars already on the screen that a user picture was saved or removed, so they
// read it again. The page that edits the profile calls changed() after a successful save.
@Injectable({ providedIn: 'root' })
export class UserPictures {
  private readonly currentVersion = signal(0);

  readonly version = this.currentVersion.asReadonly();

  changed(): void {
    this.currentVersion.update((version) => version + 1);
  }
}
