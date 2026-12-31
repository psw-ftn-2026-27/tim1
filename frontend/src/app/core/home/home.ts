import { Component, DestroyRef, ElementRef, afterNextRender, inject, signal } from '@angular/core';
import { Collaboration } from './collaboration/collaboration';
import { Hero } from './hero/hero';
import { JOURNEY_START, Journey, JourneyState } from './journey';
import { PaperMap } from './paper-map/paper-map';
import { PhoneStory } from './phone-story/phone-story';
import { PostcardGame } from './postcard-game/postcard-game';
import { Scrapbook } from './scrapbook/scrapbook';
import { TourReel } from './tour-reel/tour-reel';

@Component({
  host: { class: 'theme-light', '(window:resize)': 'fitScreen()' },
  imports: [Collaboration, Hero, PaperMap, PhoneStory, PostcardGame, Scrapbook, TourReel],
  selector: 'app-home',
  styleUrl: './home.scss',
  templateUrl: './home.html',
})
export class Home {
  protected readonly journey = signal<JourneyState>(JOURNEY_START);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      this.fitScreen();
      const journey = new Journey(this.host.nativeElement, (state) => this.journey.set(state));
      destroyRef.onDestroy(() => journey.destroy());
    });
  }

  // The height of the screen for the sections that fill it. On a phone the address bar changes it
  // during the scroll, so there only a change of the width counts.
  private fittedWidth = 0;

  protected fitScreen(): void {
    const coarse = window.matchMedia('(pointer: coarse)').matches;
    if (coarse && window.innerWidth === this.fittedWidth) return;
    this.fittedWidth = window.innerWidth;
    this.host.nativeElement.style.setProperty('--vh', `${window.innerHeight}px`);
  }
}
