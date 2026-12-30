import { Component, computed, input, output, signal } from '@angular/core';

// Veličina sloja u SVG jedinicama, istog odnosa stranica kao kartica
const WIDTH = 320;
const HEIGHT = 200;
const BRUSH_RADIUS = 18;
// Ogrebani deo se meri na mreži kvadrata: kvadrat je ogreban ako mu je trag prešao preko sredine
const CELL = 20;
const ENOUGH = 0.6;
const FLAKE_LIMIT = 12;

interface Point {
  x: number;
  y: number;
  // Prva tačka poteza: trag se ne spaja sa prethodnim
  newStroke: boolean;
}

interface Flake {
  id: number;
  x: number;
  y: number;
}

// Udaljenost tačke (x, y) od duži između tačaka from i to
function distanceToSegment(x: number, y: number, from: Point, to: Point): number {
  const dx = to.x - from.x;
  const dy = to.y - from.y;
  const lengthSquared = dx * dx + dy * dy;
  const position =
    lengthSquared === 0 ? 0 : ((x - from.x) * dx + (y - from.y) * dy) / lengthSquared;
  const clamped = Math.min(1, Math.max(0, position));
  return Math.hypot(x - (from.x + clamped * dx), y - (from.y + clamped * dy));
}

@Component({
  selector: 'app-scratch-layer',
  styleUrl: './scratch-layer.scss',
  templateUrl: './scratch-layer.html',
})
export class ScratchLayer {
  // Zahtev je već poslat, pa se trag pamti; inače nov dodir počinje od celog sloja
  readonly started = input.required<boolean>();
  // Nagrada je stigla, pa se trag vidi
  readonly open = input.required<boolean>();

  readonly touched = output<void>();
  readonly mostlyScratched = output<void>();

  protected readonly width = WIDTH;
  protected readonly height = HEIGHT;
  protected readonly brushWidth = BRUSH_RADIUS * 2;

  private readonly points = signal<Point[]>([]);
  protected readonly flakes = signal<Flake[]>([]);
  private nextFlakeId = 0;

  // „h0" crta tačku i kad potez ima samo jedan dodir
  protected readonly path = computed(() =>
    this.points()
      .map((point) => (point.newStroke ? `M${point.x} ${point.y}h0` : `L${point.x} ${point.y}`))
      .join(' '),
  );

  private readonly scratchedShare = computed(() => {
    const points = this.points();
    let scratched = 0;
    for (let x = CELL / 2; x < WIDTH; x += CELL) {
      for (let y = CELL / 2; y < HEIGHT; y += CELL) {
        const covered = points.some((point, index) => {
          const from = point.newStroke ? point : points[index - 1];
          return distanceToSegment(x, y, from, point) <= BRUSH_RADIUS;
        });
        if (covered) {
          scratched++;
        }
      }
    }
    return scratched / ((WIDTH / CELL) * (HEIGHT / CELL));
  });

  protected startStroke(event: PointerEvent): void {
    if (event.button !== 0) {
      return;
    }
    if (!this.started()) {
      this.points.set([]);
      this.flakes.set([]);
    }
    this.touched.emit();
    this.addPoint(event, true);
  }

  // Miš pomeren bez pritisnutog dugmeta ne grebe
  protected moveStroke(event: PointerEvent): void {
    if (event.buttons === 1 && this.points().length > 0) {
      this.addPoint(event, false);
    }
  }

  private addPoint(event: PointerEvent, newStroke: boolean): void {
    const box = (event.currentTarget as Element).getBoundingClientRect();
    const x = Math.round(((event.clientX - box.left) / box.width) * WIDTH);
    const y = Math.round(((event.clientY - box.top) / box.height) * HEIGHT);
    this.points.update((points) => [...points, { x, y, newStroke }]);

    if (this.open()) {
      const flake = { id: this.nextFlakeId++, x, y };
      this.flakes.update((flakes) => [...flakes.slice(1 - FLAKE_LIMIT), flake]);
    }
    if (this.scratchedShare() >= ENOUGH) {
      this.mostlyScratched.emit();
    }
  }
}
