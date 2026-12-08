import { httpResource } from '@angular/common/http';
import { Component, inject, input, linkedSignal } from '@angular/core';
import { FormField, debounce, form } from '@angular/forms/signals';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { ClubDto, MyInvitationDto } from '../../api/social-api-types';
import { ClubCard } from '../club-card/club-card';

@Component({
  imports: [ClubCard, FormField, RouterLink, RouterLinkActive],
  selector: 'app-club-list',
  styleUrl: './club-list.scss',
  templateUrl: './club-list.html',
})
export class ClubList {
  protected readonly auth = inject(Auth);

  // The "?q=" of the address ("Show all" in the header). The field starts over from it
  // every time the address changes; typing in the field does not change the address.
  readonly q = input<string>();

  // The search text starts as "?q=". The list refreshes while the user types, after a pause of 300 ms.
  private readonly model = linkedSignal(() => ({ text: this.q() ?? '' }));
  protected readonly form = form(this.model, (path) => {
    debounce(path.text, 300);
  });

  protected readonly clubs = httpResource<PageResult<ClubDto>>(
    () =>
      `/api/social/clubs?q=${encodeURIComponent(this.form.text().value())}&page=1&pageSize=20`,
  );

  // Only the number of invitations is shown here, next to "My invitations".
  protected readonly invitations = httpResource<MyInvitationDto[]>(() =>
    this.auth.isLoggedIn() ? '/api/social/clubs/invitations/mine' : undefined,
  );
}
