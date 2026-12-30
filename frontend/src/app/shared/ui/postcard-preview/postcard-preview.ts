import { DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { ProtectedImage } from '../protected-image/protected-image';

export type PostcardFrame = 'Gilded' | 'Botanical' | 'Copper' | 'Walnut' | 'Porcelain' | 'Airmail';

// How the owner arranged the postcard. The postcard DTOs of the modules have these fields too,
// so a page passes its DTO as it is.
export interface PostcardDesign {
  horizontalOffset: number;
  verticalOffset: number;
  zoom: number;
  message: string | null;
  frameDesign: PostcardFrame | null;
}

export const postcardFrames: readonly { value: PostcardFrame; label: string; styleClass: string }[] = [
  { value: 'Gilded', label: 'Zlatni pergament', styleClass: 'frame--gilded' },
  { value: 'Botanical', label: 'Herbarijum', styleClass: 'frame--botanical' },
  { value: 'Copper', label: 'Bakarni luk', styleClass: 'frame--copper' },
  { value: 'Walnut', label: 'Orah', styleClass: 'frame--walnut' },
  { value: 'Porcelain', label: 'Plavi porcelan', styleClass: 'frame--porcelain' },
  { value: 'Airmail', label: 'Avio-pošta', styleClass: 'frame--airmail' },
];

export function defaultPostcardFrame(tourId: string): PostcardFrame {
  const lastDigit = Number.parseInt(tourId.slice(-1), 16);
  // Older postcards without a saved design used the original five frames.
  return postcardFrames[lastDigit % 5]?.value ?? 'Gilded';
}

// Draws a postcard: the framed photo, the tour, the date and the message. The page passes the
// address of the photo, because the owner and a visitor read it from different addresses; the
// server decides who may see it. Without a photo the postcard shows a neutral picture.
@Component({
  selector: 'app-postcard-preview',
  imports: [DatePipe, ProtectedImage],
  templateUrl: './postcard-preview.html',
  styleUrl: './postcard-preview.scss',
})
export class PostcardPreview {
  readonly tourId = input.required<string>();
  readonly tourName = input.required<string>();
  readonly completedAt = input.required<string>();
  readonly photoUrl = input<string | null>(null);
  readonly sampleFrame = input<PostcardFrame | null>(null);
  readonly design = input<PostcardDesign>({
    horizontalOffset: 0,
    verticalOffset: 0,
    zoom: 1,
    message: null,
    frameDesign: null,
  });

  protected readonly frame = computed(() => {
    const selected = this.sampleFrame() ?? this.design().frameDesign ?? defaultPostcardFrame(this.tourId());
    return postcardFrames.find((option) => option.value === selected)?.styleClass ?? 'frame--gilded';
  });
}
