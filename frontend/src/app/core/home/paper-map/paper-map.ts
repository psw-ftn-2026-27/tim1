import { Component, computed, input, signal } from '@angular/core';
import { Scenery } from '../scenery/scenery';

const ZOOM = 2.1;
const LENS_INNER_RADIUS = 86;
const FULL_TURNS_DEG = 1080;

interface Lens {
  x: number;
  y: number;
  width: number;
  height: number;
}

// A printed map that unfolds with the scroll. A magnifying glass follows the mouse, and the compass
// needle spins when the mouse crosses it.
@Component({
  imports: [Scenery],
  selector: 'app-paper-map',
  styleUrl: './paper-map.scss',
  templateUrl: './paper-map.html',
})
export class PaperMap {
  // True from the first time the map is open; the needle greets it with one spin.
  readonly unfolded = input.required<boolean>();

  private readonly spins = signal(0);
  protected readonly needle = computed(
    () => `rotate(${(this.spins() + (this.unfolded() ? 1 : 0)) * FULL_TURNS_DEG}deg)`,
  );
  protected readonly lens = signal<Lens | null>(null);
  private spunAt = -Infinity;

  protected moveLens(event: MouseEvent): void {
    if (!this.unfolded() || !(event.currentTarget instanceof HTMLElement)) return;
    const box = event.currentTarget.getBoundingClientRect();
    const x = (event.clientX - box.left) / box.width;
    const y = (event.clientY - box.top) / box.height;
    if (Math.hypot(x - 0.112, (y - 0.84) * 0.7) < 0.066) {
      this.lens.set(null);
      this.spin();
      return;
    }
    this.lens.set({
      x: x * box.width,
      y: y * box.height,
      width: box.width,
      height: box.height,
    });
  }

  protected lensPosition(lens: Lens): string {
    return `${LENS_INNER_RADIUS - lens.x * ZOOM}px ${LENS_INNER_RADIUS - lens.y * ZOOM}px`;
  }

  protected lensSize(lens: Lens): string {
    return `${lens.width * ZOOM}px ${lens.height * ZOOM}px`;
  }

  private spin(): void {
    if (performance.now() - this.spunAt < 1500) return;
    this.spunAt = performance.now();
    this.spins.update((count) => count + 1);
  }
}
