import { Component, computed, input, output, signal } from '@angular/core';
import { PostcardPreview } from '../../../../shared/ui/postcard-preview/postcard-preview';
import { NoteColor, StickerKind, VisiblePostcardDto } from '../../api/social-api-types';

// How many postcards "Show more" adds; a photo is read only when its postcard is shown.
const SHOWN_STEP = 12;

// What the user can put in the book. Only the field that belongs to the type is used: postcardId
// for a postcard, text and color for a note, kind for a sticker.
export interface DrawerItem {
  type: 'postcard' | 'note' | 'sticker';
  postcardId: string;
  text: string;
  color: NoteColor;
  kind: StickerKind;
}

// The user pressed an item and may start dragging it; the book follows the pointer from here.
export interface DrawerGrab {
  item: DrawerItem;
  event: PointerEvent;
}

@Component({
  imports: [PostcardPreview],
  selector: 'app-scrapbook-drawer',
  styleUrl: './scrapbook-drawer.scss',
  templateUrl: './scrapbook-drawer.html',
})
export class ScrapbookDrawer {
  // Null while the postcards are not available.
  readonly postcards = input.required<VisiblePostcardDto[] | null>();
  readonly photoBaseUrl = input.required<string>();
  readonly usedPostcardIds = input.required<string[]>();

  readonly pick = output<DrawerItem>();
  readonly grab = output<DrawerGrab>();

  protected readonly colors: NoteColor[] = ['Yellow', 'Pink', 'Blue', 'White'];
  protected readonly kinds: StickerKind[] = ['Compass', 'Mountain', 'Tent', 'Plane'];

  protected readonly shownCount = signal(SHOWN_STEP);
  protected readonly shown = computed(() => (this.postcards() ?? []).slice(0, this.shownCount()));
  protected readonly canShowMore = computed(
    () => this.shownCount() < (this.postcards() ?? []).length,
  );

  protected showMore(): void {
    this.shownCount.set(this.shownCount() + SHOWN_STEP);
  }

  protected isUsed(postcard: VisiblePostcardDto): boolean {
    return this.usedPostcardIds().includes(postcard.id);
  }

  protected postcardLabel(postcard: VisiblePostcardDto): string {
    return this.isUsed(postcard)
      ? `Postcard ${postcard.tourName}, already in the scrapbook`
      : `Add postcard ${postcard.tourName}`;
  }

  protected photoUrl(postcard: VisiblePostcardDto): string | null {
    return postcard.hasPhoto ? `${this.photoBaseUrl()}/${postcard.id}/photo` : null;
  }

  protected grabPostcard(postcard: VisiblePostcardDto, event: PointerEvent): void {
    // Some browsers report a pointer over a disabled button too.
    if (!this.isUsed(postcard)) {
      this.grab.emit({ item: this.postcardItem(postcard), event });
    }
  }

  protected postcardItem(postcard: VisiblePostcardDto): DrawerItem {
    return { type: 'postcard', postcardId: postcard.id, text: '', color: 'Yellow', kind: 'Compass' };
  }

  protected noteItem(color: NoteColor): DrawerItem {
    return { type: 'note', postcardId: '', text: 'Write something…', color, kind: 'Compass' };
  }

  protected stickerItem(kind: StickerKind): DrawerItem {
    return { type: 'sticker', postcardId: '', text: '', color: 'Yellow', kind };
  }
}
