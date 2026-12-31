import { Injectable } from '@angular/core';
import { PricedTourDto } from '../api/exploration-api-types';

export interface MorphSource {
  box: DOMRect;
  // The title and the line under it on the card; a pin has none.
  title: { box: DOMRect; fontSize: number } | null;
  subtitle: { box: DOMRect; fontSize: number } | null;
}

// The opened tour grows out of the card or the pin that was clicked, and returns into it. The list
// remembers here what was clicked; the opened tour reads it. It outlives both pages.
@Injectable({ providedIn: 'root' })
export class TourMorph {
  // Known before the server answers, so the title and the picture show at once.
  tour: PricedTourDto | null = null;
  private from: 'card' | 'pin' = 'card';

  remember(tour: PricedTourDto, from: 'card' | 'pin'): void {
    this.tour = tour;
    this.from = from;
  }

  // Measured again on closing, because the list may have moved. Null when nothing is on screen.
  source(tourId: string): MorphSource | null {
    const card = document.querySelector<HTMLElement>(`[data-tour-card="${tourId}"]`);
    if (this.from === 'card' && card) {
      card.scrollIntoView({ block: 'nearest' });
      const text = (selector: string) => {
        const element = card.querySelector(selector);
        return element
          ? {
              box: element.getBoundingClientRect(),
              fontSize: parseFloat(getComputedStyle(element).fontSize),
            }
          : null;
      };
      return {
        box: card.getBoundingClientRect(),
        title: text('.name'),
        subtitle: text('.nearby'),
      };
    }
    const pin = document.querySelector(`[data-tour-pin="${tourId}"] svg`);
    return pin ? { box: pin.getBoundingClientRect(), title: null, subtitle: null } : null;
  }
}
