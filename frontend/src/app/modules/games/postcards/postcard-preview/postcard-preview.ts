import { DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { PostcardFrame, SavePostcardDto } from '../../api/games-api-types';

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
  readonly sampleFrame = input<PostcardFrame | null>(null);
  readonly design = input<SavePostcardDto>({
    photoId: null,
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
