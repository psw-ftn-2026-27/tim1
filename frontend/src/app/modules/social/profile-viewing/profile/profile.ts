import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { UserAvatar } from '../../../../shared/ui/user-avatar/user-avatar';
import { serverMessage } from '../../../../shared/util/server-message';
import { ProfileDto } from '../../api/social-api-types';
import { ProfileViewing } from '../profile-viewing';

@Component({
  imports: [RouterLink, UserAvatar],
  selector: 'app-profile',
  styleUrl: './profile.scss',
  templateUrl: './profile.html',
})
export class Profile {
  private readonly auth = inject(Auth);
  private readonly profileViewing = inject(ProfileViewing);

  readonly userId = input.required<string>();

  protected readonly profile = httpResource<ProfileDto>(
    () => `/api/social/profiles/${this.userId()}`,
  );

  // The server answers 404 when the account is not an explorer.
  protected readonly missing = computed(() => {
    const failure = this.profile.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly isOwn = computed(
    () => this.profile.hasValue() && this.profile.value().userId === this.auth.user()?.id,
  );

  // Only explorers can follow others, so the other visitors see no follow button.
  protected readonly canFollow = computed(
    () => !this.isOwn() && this.auth.user()?.roles.includes('explorer') === true,
  );

  // True while "Stop following?" replaces the "Following" button.
  protected readonly confirmingStop = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // Every command reloads the profile, also after a failure: the server may have refused because
  // the relation changed in the meantime, and the button should show the new one.
  protected async follow(recipientId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.profileViewing.sendFollowRequest(recipientId);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Request was not sent.'));
    } finally {
      this.pending.set(false);
      this.profile.reload();
    }
  }

  protected async withdraw(requestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.profileViewing.withdrawFollowRequest(requestId);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Request was not withdrawn.'));
    } finally {
      this.pending.set(false);
      this.profile.reload();
    }
  }

  protected async stopFollowing(requestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.profileViewing.stopFollowing(requestId);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'You are still following this user.'));
    } finally {
      this.confirmingStop.set(false);
      this.pending.set(false);
      this.profile.reload();
    }
  }
}
