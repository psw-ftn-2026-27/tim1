import { httpResource } from '@angular/common/http';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { serverMessage } from '../../../../shared/util/server-message';
import { MyPostcardDto, ScrapbookDto } from '../../api/social-api-types';
import { ScrapbookArranging } from '../scrapbook-arranging';
import { ScrapbookBook } from '../scrapbook-book/scrapbook-book';

@Component({
  imports: [RouterLink, ScrapbookBook],
  selector: 'app-edit-scrapbook',
  styleUrl: './edit-scrapbook.scss',
  templateUrl: './edit-scrapbook.html',
})
export class EditScrapbook {
  protected readonly auth = inject(Auth);
  private readonly scrapbookArranging = inject(ScrapbookArranging);
  private readonly router = inject(Router);

  protected readonly scrapbook = httpResource<ScrapbookDto>(() => {
    const user = this.auth.user();
    return user === null ? undefined : `/api/social/profiles/${user.id}/scrapbook`;
  });

  // The owner's own album, because the drawer also shows postcards that are not in the scrapbook.
  protected readonly postcards = httpResource<MyPostcardDto[]>(() => '/api/social/postcards');
  protected readonly loadedPostcards = computed(() =>
    this.postcards.hasValue() ? this.postcards.value() : null,
  );

  // What the user has arranged so far; the saved scrapbook until the first change.
  private readonly draft = linkedSignal(() =>
    this.scrapbook.hasValue() ? this.scrapbook.value() : null,
  );

  // Postcards that others cannot see yet; saving makes them visible.
  private readonly hasNewPostcards = computed(() => {
    const saved = this.scrapbook.hasValue() ? this.scrapbook.value().postcards : [];
    const savedIds = saved.map((postcard) => postcard.postcardId);
    return this.draft()?.postcards.some((postcard) => !savedIds.includes(postcard.postcardId));
  });

  protected readonly changed = signal(false);
  // True while the warning about what others will see waits for an answer.
  protected readonly confirming = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected arrange(scrapbook: ScrapbookDto): void {
    this.draft.set(scrapbook);
    this.changed.set(true);
    // The user agreed to the scrapbook as it was, so a changed one asks again.
    this.confirming.set(false);
  }

  protected async save(userId: string): Promise<void> {
    if (this.hasNewPostcards()) {
      this.error.set(null);
      this.confirming.set(true);
      return;
    }
    await this.publish(userId);
  }

  protected async publish(userId: string): Promise<void> {
    const draft = this.draft();
    if (draft === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.scrapbookArranging.arrange(draft);
      await this.router.navigate(['/social/profiles', userId]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the scrapbook.'));
    } finally {
      this.confirming.set(false);
      this.pending.set(false);
    }
  }
}
