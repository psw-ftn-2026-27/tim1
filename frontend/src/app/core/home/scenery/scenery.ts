import { Component, computed, input } from '@angular/core';
import { SCENERY, Scenery as SceneryData } from './scenery-paths';

// One silhouette: hills that rise above their section, or a forest along the bottom of the screen.
// The home page moves the layers with the scroll, through data-shift.
@Component({
  host: { '[class]': 'kind()', 'aria-hidden': 'true' },
  selector: 'app-scenery',
  styleUrl: './scenery.scss',
  templateUrl: './scenery.html',
})
export class Scenery {
  readonly name = input.required<keyof typeof SCENERY>();
  readonly kind = input<'hills' | 'forest'>('hills');

  protected readonly scenery = computed<SceneryData>(() => SCENERY[this.name()]);
}
