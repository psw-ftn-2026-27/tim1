import { Component, input, output } from '@angular/core';
import { UserLink } from '../../../../shared/ui/user-link/user-link';
import { FollowingDto } from '../../api/social-api-types';

@Component({
  imports: [UserLink],
  selector: 'app-following-card',
  styleUrl: './following-card.scss',
  templateUrl: './following-card.html',
})
export class FollowingCard {
  readonly following = input.required<FollowingDto>();
  readonly disabled = input(false);
  readonly stopClicked = output<string>();
}
