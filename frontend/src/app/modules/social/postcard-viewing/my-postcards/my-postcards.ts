import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PostcardPreview } from '../../../../shared/ui/postcard-preview/postcard-preview';
import { MyPostcardDto } from '../../api/social-api-types';

// How many postcards "Show more" adds. The server returns the whole album at once, but a photo is
// read only when its postcard is shown.
const SHOWN_STEP = 12;

@Component({
  imports: [PostcardPreview, RouterLink],
  selector: 'app-my-postcards',
  styleUrl: './my-postcards.scss',
  templateUrl: './my-postcards.html',
})
export class MyPostcards {
  protected readonly auth = inject(Auth);

  protected readonly postcards = httpResource<MyPostcardDto[]>(() => '/api/social/postcards');

  protected readonly shownCount = signal(SHOWN_STEP);

  protected readonly shown = computed(() =>
    this.postcards.hasValue() ? this.postcards.value().slice(0, this.shownCount()) : [],
  );

  protected readonly canShowMore = computed(
    () => this.postcards.hasValue() && this.shownCount() < this.postcards.value().length,
  );

  protected showMore(): void {
    this.shownCount.set(this.shownCount() + SHOWN_STEP);
  }

  protected photoUrl(postcard: MyPostcardDto): string | null {
    return postcard.hasPhoto ? `/api/social/postcards/${postcard.id}/photo` : null;
  }
}
