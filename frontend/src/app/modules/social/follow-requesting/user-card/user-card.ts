import { Component, input, output } from '@angular/core';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { UserToFollowDto } from '../../api/social-api-types';

@Component({
  imports: [UserLink],
  selector: 'app-user-card',
  styleUrl: './user-card.scss',
  templateUrl: './user-card.html',
})
export class UserCard {
  readonly user = input.required<UserToFollowDto>();
  readonly disabled = input(false);
  readonly sendClicked = output<string>();
}
