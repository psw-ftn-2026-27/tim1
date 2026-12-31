import { httpResource } from '@angular/common/http';
import {
  Component,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { formatLength } from '../../../../shared/util/format-length';
import { serverMessage } from '../../../../shared/util/server-message';
import { KeypointPreviewDto, TourPreviewDto } from '../../api/exploration-api-types';
import { RouteMap } from '../route-map/route-map';
import {
  DIFFICULTY_LABELS,
  TRANSPORT_LABELS,
  formatHours,
  formatPrice,
  illustration,
  nearbyTown,
} from '../tour-look';
import { MorphSource, TourMorph } from '../tour-morph';

const OPEN_MS = 680;
const CLOSE_MS = 520;

// The opened tour. It grows out of the card or the pin that was clicked, and on leaving for the
// list it returns into it: the route's canDeactivate waits for returnToList().
@Component({
  host: { class: 'theme-light', '(document:keydown.escape)': 'goBack()', '(scroll)': 'onScroll()' },
  imports: [ProtectedImage, RouteMap, RouterLink],
  selector: 'app-tour-preview',
  styleUrl: './tour-preview.scss',
  templateUrl: './tour-preview.html',
})
export class TourPreview {
  readonly id = input.required<string>();

  protected readonly auth = inject(Auth);
  private readonly morph = inject(TourMorph);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly preview = httpResource<TourPreviewDto>(() =>
    this.auth.isLoggedIn() ? `/api/exploration/tours/${this.id()}/preview` : undefined,
  );
  protected readonly errorMessage = computed(() =>
    serverMessage(this.preview.error(), 'Tura nije mogla da se učita.'),
  );

  // The list already knows the tour, so its name and picture do not wait for the server.
  private readonly known = computed(() =>
    this.morph.tour?.id === this.id() ? this.morph.tour : null,
  );
  private readonly tour = computed(
    () => (this.preview.hasValue() ? this.preview.value().tour : null) ?? this.known(),
  );
  protected readonly name = computed(() => this.tour()?.name ?? 'Tura');
  protected readonly image = computed(() => {
    const tour = this.tour();
    return tour === null ? 'none' : `url('${illustration(tour)}')`;
  });
  protected readonly nearby = computed(() => {
    const first = this.preview.hasValue() ? this.preview.value().keypoints.at(0) : undefined;
    const location = this.known()?.firstKeypointLocation ?? first?.location;
    return location ? nearbyTown(location) : '';
  });
  protected readonly hiddenCount = computed(() => {
    if (!this.preview.hasValue()) return 0;
    const { keypointCount, keypoints } = this.preview.value();
    return keypointCount - keypoints.length;
  });

  protected readonly hoveredId = signal<string | null>(null);
  protected readonly formatLength = formatLength;
  protected readonly formatHours = formatHours;
  protected readonly formatPrice = formatPrice;
  protected readonly difficultyLabels = DIFFICULTY_LABELS;
  protected readonly transportLabels = TRANSPORT_LABELS;
  protected readonly scrollingDown = signal(false);
  private lastScroll = 0;
  private closing = false;

  constructor() {
    afterNextRender(() => {
      const source = this.morph.source(this.id());
      // Opened from its address: there is nothing to grow from, so the tour just appears.
      if (source && this.known()) void this.animate(source, true);
      this.host.nativeElement.querySelector<HTMLElement>('.back')?.focus({ preventScroll: true });
    });
  }

  protected imageUrl(keypoint: KeypointPreviewDto): string {
    return `/api/exploration/tours/${this.id()}/preview/keypoints/${keypoint.id}/image`;
  }

  protected onScroll(): void {
    const y = this.host.nativeElement.scrollTop;
    if (Math.abs(y - this.lastScroll) < 10) return;
    this.scrollingDown.set(y > this.lastScroll && y > 80);
    this.lastScroll = y;
  }

  protected goBack(): void {
    this.host.nativeElement.querySelector<HTMLElement>('.back')?.click();
  }

  // True when the page may close; the router waits for the animation.
  async returnToList(): Promise<boolean> {
    if (this.closing) return true;
    this.closing = true;
    const source = this.morph.source(this.id());
    this.host.nativeElement.scrollTop = 0;
    if (source) await this.animate(source, false);
    return true;
  }

  // One movement for both directions: the start is the card or the pin, the end the whole window.
  private async animate(source: MorphSource, opening: boolean): Promise<void> {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const host = this.host.nativeElement;
    const window_ = host.getBoundingClientRect();
    const options: KeyframeAnimationOptions = {
      duration: opening ? OPEN_MS : CLOSE_MS,
      easing: opening ? 'cubic-bezier(0.55, 0, 0.1, 1)' : 'cubic-bezier(0.85, 0, 0.5, 1)',
      direction: opening ? 'normal' : 'reverse',
      fill: 'both',
    };
    const animations: Animation[] = [];
    // Green like the card while it grows; the light body fades in over it.
    host.style.background = 'var(--color-primary)';
    const run = (selector: string, keyframes: PropertyIndexedKeyframes) => {
      const element = host.querySelector(selector);
      if (element) animations.push(element.animate(keyframes, options));
    };

    const { box } = source;
    const edges = [
      box.top - window_.top,
      window_.right - box.right,
      window_.bottom - box.bottom,
      box.left - window_.left,
    ].map((edge) => `${Math.max(0, edge).toFixed(1)}px`);
    animations.push(
      host.animate(
        {
          clipPath: [
            `inset(${edges.join(' ')} round ${source.title ? 20 : 17}px)`,
            'inset(0px 0px 0px 0px round 0px)',
          ],
        },
        options,
      ),
    );

    const photo = host.querySelector('.photo')?.getBoundingClientRect();
    if (source.title && photo) {
      const scale = Math.max(box.width, box.height * 1.6) / photo.width;
      const x = box.left + box.width / 2 - (photo.left + photo.width / 2);
      const y = box.top + box.height / 2 - (photo.top + photo.height / 2);
      run('.photo', { transform: [`translate(${x}px, ${y}px) scale(${scale})`, 'none'] });
      run('.card-shade', { opacity: [1, 0.6, 0], offset: [0, 0.6, 1] });
      run('.photo-shade', { opacity: [0, 1] });
      for (const [selector, from] of [
        ['.name', source.title],
        ['.nearby', source.subtitle],
      ] as const) {
        const element = host.querySelector(selector);
        if (!element || !from) continue;
        const to = element.getBoundingClientRect();
        const size = from.fontSize / parseFloat(getComputedStyle(element).fontSize);
        run(selector, {
          transform: [
            `translate(${from.box.left - to.left}px, ${from.box.top - to.top}px) scale(${size})`,
            'none',
          ],
        });
      }
    } else {
      run('.brass', { opacity: [1, 1, 0], offset: [0, 0.3, 0.8] });
      run('.photo', { transform: ['scale(1.25)', 'none'] });
      run('.name', {
        opacity: [0, 0, 1],
        transform: ['translateY(40px)', 'translateY(40px)', 'none'],
        offset: [0, 0.45, 1],
      });
    }
    for (const selector of ['.body', '.wave', '.bar', '.buy-bar']) {
      run(selector, { opacity: [0, 0, 1], offset: [0, 0.62, 1] });
    }
    await Promise.allSettled(animations.map((animation) => animation.finished));
    // After closing the last frame stays until the router removes the page.
    if (!opening) return;
    host.style.background = '';
    animations.forEach((animation) => animation.cancel());
  }
}
