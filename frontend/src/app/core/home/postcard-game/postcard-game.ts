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
import { Scenery } from '../scenery/scenery';

const PIECES = 6;

// A postcard cut into six turned pieces. It works without an account.
@Component({
  imports: [RouterLink, Scenery],
  selector: 'app-postcard-game',
  styleUrl: './postcard-game.scss',
  templateUrl: './postcard-game.html',
})
export class PostcardGame {
  // Quarter turns of each piece; it is in place at every multiple of four.
  protected readonly turns = signal([3, 0, 2, 3, 0, 1]);
  protected readonly moves = signal(0);
  protected readonly inPlace = computed(() => this.turns().filter((turn) => turn % 4 === 0).length);
  protected readonly done = computed(() => this.inPlace() === PIECES);
  // A drawn hand shows once what to do, unless the visitor already plays.
  protected readonly hint = signal<'hidden' | 'pointing' | 'pressing'>('hidden');

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef);
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
      const card = host.nativeElement.querySelector('.postcard');
      if (!card) return;
      const timers: number[] = [];
      const observer = new IntersectionObserver(
        (entries) => {
          if (!entries.some((entry) => entry.isIntersecting)) return;
          observer.disconnect();
          timers.push(
            window.setTimeout(() => this.showHint('pointing'), 500),
            window.setTimeout(() => this.showHint('pressing'), 1350),
            window.setTimeout(() => this.hint.set('hidden'), 2100),
          );
        },
        { rootMargin: '0px 0px -40% 0px' },
      );
      observer.observe(card);
      destroyRef.onDestroy(() => {
        observer.disconnect();
        timers.forEach((timer) => clearTimeout(timer));
      });
    });
  }

  protected play(piece: number): void {
    if (this.done()) return;
    this.hint.set('hidden');
    this.moves.update((count) => count + 1);
    this.turn(piece);
  }

  protected position(piece: number): string {
    return `${(piece % 3) * 50}% ${piece > 2 ? 100 : 0}%`;
  }

  private showHint(step: 'pointing' | 'pressing'): void {
    if (this.moves() > 0) return;
    this.hint.set(step);
    if (step === 'pressing') this.turn(0);
  }

  private turn(piece: number): void {
    this.turns.update((turns) => turns.map((turn, index) => (index === piece ? turn + 1 : turn)));
  }
}
