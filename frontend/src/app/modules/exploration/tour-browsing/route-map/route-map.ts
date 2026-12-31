import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  input,
} from '@angular/core';
import { KeypointPreviewDto } from '../../api/exploration-api-types';
import {
  SerbiaPicture,
  View,
  drawSerbia,
  loadSerbia,
  sketchRoute,
} from '../serbia-map/serbia-drawing';

const DRAW_AFTER_MS = 250;
const DRAW_MS = 1500;
const MARGIN = 96;

// The path of one tour: the line draws itself and the numbered places come out along it.
@Component({
  selector: 'app-route-map',
  styleUrl: './route-map.scss',
  templateUrl: './route-map.html',
})
export class RouteMap {
  readonly keypoints = input.required<KeypointPreviewDto[]>();
  readonly activeId = input<string | null>(null);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly route = computed(() =>
    sketchRoute(this.keypoints().map(({ location }) => location)),
  );
  private picture: SerbiaPicture | null = null;
  private part = 0;
  private frame = 0;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const resized = new ResizeObserver(() => this.draw());
      resized.observe(this.host.nativeElement);
      destroyRef.onDestroy(() => {
        resized.disconnect();
        cancelAnimationFrame(this.frame);
      });
      // Without the drawing the list of places next to the map still tells the way.
      loadSerbia().then(
        (picture) => {
          this.picture = picture;
          this.start();
        },
        () => undefined,
      );
    });
  }

  // How long a place waits before it comes out: as long as the line needs to reach it.
  protected delay(index: number): string {
    return `${0.3 + (1.4 * index) / Math.max(1, this.keypoints().length - 1)}s`;
  }

  private start(): void {
    this.host.nativeElement.classList.add('drawing');
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const startedAt = performance.now() + (calm ? -DRAW_MS : DRAW_AFTER_MS);
    const step = (now: number) => {
      const t = Math.max(0, Math.min(1, (now - startedAt) / DRAW_MS));
      this.part = t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
      this.draw();
      if (t < 1) this.frame = requestAnimationFrame(step);
    };
    this.frame = requestAnimationFrame(step);
  }

  private draw(): void {
    const host = this.host.nativeElement;
    const canvas = host.querySelector('canvas');
    if (!this.picture || !canvas) return;
    const route = this.route();
    const xs = route.line.map(([x]) => x);
    const ys = route.line.map(([, y]) => y);
    const [west, east] = [Math.min(...xs), Math.max(...xs)];
    const [north, south] = [Math.min(...ys), Math.max(...ys)];
    const scale = Math.min(
      30,
      (host.clientWidth - MARGIN) / Math.max(0.5, east - west),
      (host.clientHeight - MARGIN) / Math.max(0.5, south - north),
    );
    const view: View = { scale, x: (west + east) / 2, y: (north + south) / 2 };
    drawSerbia(canvas, this.picture, view, {
      route: { line: route.line, stops: [] },
      routePart: this.part,
      routeWidth: 7,
      towns: scale < 14,
    });
    host.querySelectorAll<HTMLElement>('.place').forEach((element, index) => {
      const stop = route.stops[index];
      if (!stop) return;
      const x = (stop[0] - view.x) * scale + host.clientWidth / 2;
      const y = (stop[1] - view.y) * scale + host.clientHeight / 2;
      element.style.transform = `translate(${x.toFixed(1)}px, ${y.toFixed(1)}px)`;
    });
  }
}
