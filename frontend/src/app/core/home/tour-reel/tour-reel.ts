import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { REEL_PLACES, SAMPLE_TOURS } from './sample-tours';

const FULL_SPEED = 16; // places per second
const SLOWING = 2.6;
const NEXT_TOUR_MS = 9500;

// The list of places spins, slows down on the place of a tour, and its card opens there.
type Phase = 'idle' | 'spin' | 'aim' | 'press' | 'open';

@Component({
  host: { '(window:scroll)': 'begin()', '(window:resize)': 'place(0)' },
  imports: [RouterLink],
  selector: 'app-tour-reel',
  styleUrl: './tour-reel.scss',
  templateUrl: './tour-reel.html',
})
export class TourReel {
  // The list repeats, so the strip can spin without an end.
  protected readonly places = Array.from({ length: 5 }, () => REEL_PLACES).flat();
  protected readonly phase = signal<Phase>('idle');
  private readonly tourIndex = signal(0);
  protected readonly tour = computed(() => SAMPLE_TOURS[this.tourIndex()]);
  protected readonly scrim = computed(() => {
    const [top, middle, bottom] = this.tour().shade.map((alpha) => `rgb(10 32 22 / ${alpha})`);
    return `linear-gradient(180deg, ${top} 30%, ${middle} 48%, ${middle} 64%, ${bottom} 80%)`;
  });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private position = 3;
  private spins = 0;
  private frame = 0;
  private timers: number[] = [];

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      this.place(0);
      const observer = new IntersectionObserver((entries) => {
        if (entries.some((entry) => entry.isIntersecting)) this.begin();
      });
      observer.observe(this.host.nativeElement);
      destroyRef.onDestroy(() => {
        observer.disconnect();
        this.stop();
      });
    });
  }

  protected begin(): void {
    if (this.phase() === 'idle') this.spin();
  }

  protected next(): void {
    if (this.phase() === 'open' || this.phase() === 'idle') this.spin();
  }

  // Puts the strip so that the current place is in the middle of five visible rows.
  protected place(speed: number): void {
    const view = this.host.nativeElement.querySelector<HTMLElement>('.window');
    const strip = this.host.nativeElement.querySelector<HTMLElement>('.strip');
    if (!view || !strip) return;
    const row = view.clientHeight / 5;
    strip.style.transform = `translate3d(0, ${-(this.position - 2) * row}px, 0)`;
    const coarse = window.matchMedia('(pointer: coarse)').matches;
    strip.style.filter = speed > 0.05 && !coarse ? `blur(${Math.min(5, speed * 9)}px)` : 'none';
  }

  // At what angle a stop's label stays inside the card.
  protected edge(x: number): 'left' | 'middle' | 'right' {
    if (x > 82) return 'right';
    return x < 18 ? 'left' : 'middle';
  }

  private spin(): void {
    this.stop();
    const index = this.spins % SAMPLE_TOURS.length;
    this.spins++;
    const goal = REEL_PLACES.indexOf(SAMPLE_TOURS[index].place);
    const count = REEL_PLACES.length;

    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      this.position = goal + count;
      this.place(0);
      this.tourIndex.set(index);
      this.phase.set('open');
      return;
    }

    this.phase.set('spin');
    let previous: number | null = null;
    let spinning = 0;
    let slowing = -1; // below 0 while the strip still runs at full speed
    let from = 0;
    let to = 0;
    let duration = 1;
    const step = (now: number) => {
      const elapsed = previous === null ? 0.016 : Math.min(0.05, (now - previous) / 1000);
      previous = now;
      if (slowing < 0) {
        spinning += elapsed;
        const speed = FULL_SPEED * Math.min(1, spinning / 0.35);
        this.position = ((((this.position + speed * elapsed - 2) % count) + count) % count) + 2;
        this.place(speed * 0.016);
        // It slows down only once the visitor can see it.
        if (spinning > 0.7 && this.visiblePart() > 0.5) {
          from = this.position;
          to = goal;
          while (to < from + 12) to += count;
          duration = ((to - from) * SLOWING) / FULL_SPEED;
          slowing = 0;
        }
      } else {
        slowing = Math.min(1, slowing + elapsed / duration);
        this.position = from + (to - from) * (1 - Math.pow(1 - slowing, SLOWING));
        this.place(FULL_SPEED * Math.pow(1 - slowing, SLOWING - 1) * 0.016);
      }
      if (slowing < 0 && spinning > 1 && this.visiblePart() === 0) {
        // Scrolled away: the loop stops and starts again when the section returns.
        this.phase.set('idle');
        this.spins--;
        return;
      }
      if (slowing < 1) {
        this.frame = requestAnimationFrame(step);
        return;
      }
      this.position = to;
      this.place(0);
      this.tourIndex.set(index);
      this.after(120, () => this.phase.set('aim'));
      this.after(900, () => this.phase.set('press'));
      this.after(1130, () => {
        this.phase.set('open');
        // Every tour opens by itself once; after that only the button spins.
        if (this.spins < SAMPLE_TOURS.length) this.after(NEXT_TOUR_MS, () => this.spinIfSeen());
      });
    };
    this.frame = requestAnimationFrame(step);
  }

  private spinIfSeen(): void {
    if (this.visiblePart() > 0.3) this.spin();
    else this.after(700, () => this.spinIfSeen());
  }

  private visiblePart(): number {
    const box = this.host.nativeElement.querySelector('.window')?.getBoundingClientRect();
    if (!box) return 0;
    const seen = Math.min(box.bottom, window.innerHeight) - Math.max(box.top, 0);
    return Math.max(0, seen) / (Math.min(box.height, window.innerHeight) || 1);
  }

  private after(milliseconds: number, action: () => void): void {
    this.timers.push(window.setTimeout(action, milliseconds));
  }

  private stop(): void {
    cancelAnimationFrame(this.frame);
    this.timers.forEach((timer) => clearTimeout(timer));
    this.timers = [];
  }
}
