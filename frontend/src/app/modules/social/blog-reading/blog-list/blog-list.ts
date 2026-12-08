import { httpResource } from '@angular/common/http';
import { Component, inject, input, linkedSignal } from '@angular/core';
import { FormField, debounce, form } from '@angular/forms/signals';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { BlogDto, FollowCountsDto } from '../../api/social-api-types';
import { BlogCard } from '../blog-card/blog-card';

@Component({
  imports: [BlogCard, FormField, RouterLink, RouterLinkActive],
  selector: 'app-blog-list',
  styleUrl: './blog-list.scss',
  templateUrl: './blog-list.html',
})
export class BlogList {
  protected readonly auth = inject(Auth);

  // The "?q=" of the address ("Show all" in the header). The field starts over from it
  // every time the address changes; typing in the field does not change the address.
  readonly q = input<string>();

  // The search text starts as "?q=". The list refreshes while the user types, after a pause of 300 ms.
  private readonly model = linkedSignal(() => ({ text: this.q() ?? '' }));
  protected readonly form = form(this.model, (path) => {
    debounce(path.text, 300);
  });

  protected readonly blogs = httpResource<PageResult<BlogDto>>(
    () =>
      `/api/social/blogs/published?q=${encodeURIComponent(this.form.text().value())}&page=1&pageSize=20`,
  );

  protected readonly counts = httpResource<FollowCountsDto>(() =>
    this.auth.isLoggedIn() ? '/api/social/follow-counts' : undefined,
  );

  protected readonly pendingCount = httpResource<number>(() =>
    this.auth.isLoggedIn() ? '/api/social/follow-requests/received/pending-count' : undefined,
  );
}
