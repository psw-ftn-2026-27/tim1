import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UserAvatar } from '../user-avatar/user-avatar';

// Shows a user as an avatar and a name that together are one link to the profile. Any module
// may use it; it needs only the ID and the username its own DTO already carries.
@Component({
  host: { '[class.user-link--small]': 'small()' },
  imports: [RouterLink, UserAvatar],
  selector: 'app-user-link',
  styleUrl: './user-link.scss',
  templateUrl: './user-link.html',
})
export class UserLink {
  readonly userId = input.required<string>();
  // Null when the account no longer exists. Some DTOs carry an empty name instead; both
  // show "Unknown user" without a link.
  readonly username = input.required<string | null>();
  // An optional line under the name, for example a date. It is not part of the link.
  readonly meta = input('');
  // The small size is for the header.
  readonly small = input(false);
}
