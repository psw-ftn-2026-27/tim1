import { Component, DestroyRef, ElementRef, afterNextRender, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Globe } from './globe';

const INTRO_SEEN_KEY = 'explorer.intro';

@Component({
  host: {
    '(click)': 'globe?.skip()',
    '(window:keydown)': 'globe?.skip()',
    '(window:resize)': 'globe?.redraw()',
    '(window:scroll)': 'globe?.skip()',
  },
  selector: 'app-hero',
  styleUrl: './hero.scss',
  templateUrl: './hero.html',
})
export class Hero {
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected globe: Globe | null = null;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const host = this.host.nativeElement;
      const canvas = host.querySelector('canvas');
      const title = host.querySelector<HTMLElement>('.title');
      if (!canvas || !title) return;
      const globe = new Globe(host, canvas, title);
      this.globe = globe;
      destroyRef.onDestroy(() => globe.destroy());

      // The intro plays once per session; after that the final state shows at once.
      const seen = sessionStorage.getItem(INTRO_SEEN_KEY) !== null;
      sessionStorage.setItem(INTRO_SEEN_KEY, 'yes');
      void globe.start(!seen);
      void document.fonts?.ready.then(() => globe.redraw());
    });
  }

  // "Krenimo!": first the camera dives into Serbia, then the tour map opens.
  protected async goToTours(event: MouseEvent): Promise<void> {
    // A click that opens a new tab stays an ordinary link.
    if (event.ctrlKey || event.metaKey || event.shiftKey) return;
    event.preventDefault();
    event.stopPropagation();
    await this.globe?.diveIn();
    await this.router.navigate(['/exploration']);
  }
}
