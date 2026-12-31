import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { CoordinateDto } from '../../api/exploration-api-types';
import {
  DrawnRoute,
  Point,
  SerbiaPicture,
  View,
  drawSerbia,
  loadSerbia,
  toCoordinate,
  toKm,
} from './serbia-drawing';

export interface TourPin {
  id: string;
  name: string;
  location: CoordinateDto;
}

export interface SearchArea {
  name: string;
  center: CoordinateDto;
  radiusKm: number;
}

// West, north, east and south edge in kilometres.
type Box = [number, number, number, number];

const SERBIA: Box = [-156, -220, 174, 262];
const NARROW = 860;
const MIN_SCALE = 1;
const MAX_SCALE = 34;

const clamp = (x: number, low: number, high: number) => Math.max(low, Math.min(high, x));
const easeInOut = (t: number) => (t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2);

// The map behind the tour list. At rest it shows only the pins; the tour in "route" is approached
// and its path is drawn, and without it the map returns to where it was.
@Component({
  selector: 'app-serbia-map',
  styleUrl: './serbia-map.scss',
  templateUrl: './serbia-map.html',
})
export class SerbiaMap {
  readonly pins = input.required<TourPin[]>();
  readonly activeId = input<string | null>(null);
  readonly area = input<SearchArea | null>(null);
  readonly route = input<DrawnRoute | null>(null);
  // When on, a click on the map chooses a place.
  readonly choosing = input(false);
  readonly pinEntered = output<string>();
  readonly pinLeft = output<void>();
  readonly pinOpened = output<string>();
  readonly placeChosen = output<CoordinateDto>();

  protected readonly failed = signal(false);
  protected readonly dragging = signal(false);
  private readonly picture = signal<SerbiaPicture | null>(null);
  protected readonly ready = computed(() => this.picture() !== null);
  private readonly areaBox = computed<Box>(() => {
    const area = this.area();
    if (area === null) return SERBIA;
    const [x, y] = toKm(area.center);
    return [x - area.radiusKm, y - area.radiusKm, x + area.radiusKm, y + area.radiusKm];
  });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  private view: View = { x: 8, y: 20, scale: 1.5 };
  // Where the map was before it approached a tour.
  private viewBefore: View | null = null;
  // The visitor moved the map, so a new size of the window must not move it back.
  private touched = false;
  private flight = 0;
  private drawing = 0;
  private sharpen = 0;
  private routePart = 0;
  private readonly pointers = new Map<number, Point>();
  private dragged = 0;
  private pinchDistance = 0;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const resized = new ResizeObserver(() => {
        if (!this.touched && this.viewBefore === null) this.view = this.fit(this.areaBox());
        this.draw();
      });
      resized.observe(this.host.nativeElement);
      // The browser would scroll the page; Angular's listeners are passive and cannot stop it.
      const onWheel = (event: WheelEvent) => this.wheel(event);
      this.host.nativeElement.addEventListener('wheel', onWheel, { passive: false });
      destroyRef.onDestroy(() => {
        resized.disconnect();
        this.host.nativeElement.removeEventListener('wheel', onWheel);
        cancelAnimationFrame(this.flight);
        cancelAnimationFrame(this.drawing);
        clearTimeout(this.sharpen);
      });
      loadSerbia().then(
        (picture) => {
          const target = this.fit(this.areaBox());
          this.view = this.calm
            ? target
            : { x: target.x, y: target.y - 30, scale: target.scale * 1.6 };
          this.picture.set(picture);
          this.fly(target, 1000);
          void document.fonts?.load('600 14px Figtree').then(() => this.draw());
        },
        () => this.failed.set(true),
      );
    });

    // The canvas is outside Angular's templates, so these inputs move and redraw it by hand.
    effect(() => {
      const box = this.areaBox();
      if (!untracked(this.picture)) return;
      this.touched = false;
      this.viewBefore = null;
      this.fly(this.fit(box), 700);
    });
    effect(() => {
      const route = this.route();
      if (untracked(this.picture)) this.showRoute(route);
    });
    effect(() => {
      this.pins();
      this.draw();
    });
  }

  protected zoomIn(): void {
    this.touched = true;
    this.fly(this.zoomed(1.7), 380);
  }

  protected zoomOut(): void {
    this.touched = true;
    this.fly(this.zoomed(1 / 1.7), 380);
  }

  protected pointerDown(event: PointerEvent): void {
    if (event.target instanceof Element && event.target.closest('button')) return;
    if (event.currentTarget instanceof HTMLElement) {
      event.currentTarget.setPointerCapture(event.pointerId);
    }
    this.pointers.set(event.pointerId, [event.clientX, event.clientY]);
    this.dragged = 0;
    this.dragging.set(true);
    cancelAnimationFrame(this.flight);
    if (this.pointers.size === 2) this.pinchDistance = this.pointerDistance();
  }

  protected pointerMove(event: PointerEvent): void {
    const last = this.pointers.get(event.pointerId);
    if (!last) return;
    const next: Point = [event.clientX, event.clientY];
    this.touched = true;
    if (this.pointers.size === 1) {
      this.view = {
        scale: this.view.scale,
        x: clamp(this.view.x - (next[0] - last[0]) / this.view.scale, -260, 260),
        y: clamp(this.view.y - (next[1] - last[1]) / this.view.scale, -320, 340),
      };
      this.dragged += Math.abs(next[0] - last[0]) + Math.abs(next[1] - last[1]);
    }
    this.pointers.set(event.pointerId, next);
    if (this.pointers.size === 2) {
      const distance = this.pointerDistance();
      const [a, b] = [...this.pointers.values()];
      const box = this.host.nativeElement.getBoundingClientRect();
      this.view = this.zoomed(distance / (this.pinchDistance || distance), [
        (a[0] + b[0]) / 2 - box.left,
        (a[1] + b[1]) / 2 - box.top,
      ]);
      this.pinchDistance = distance;
      this.dragged = Infinity;
    }
    this.draw(true);
  }

  protected pointerUp(event: PointerEvent): void {
    const wasDown = this.pointers.delete(event.pointerId);
    if (this.pointers.size > 0) return;
    this.dragging.set(false);
    if (!wasDown || event.type === 'pointercancel' || this.dragged > 6 || !this.choosing()) return;
    const box = this.host.nativeElement.getBoundingClientRect();
    this.placeChosen.emit(
      toCoordinate([
        this.view.x + (event.clientX - box.left - box.width / 2) / this.view.scale,
        this.view.y + (event.clientY - box.top - box.height / 2) / this.view.scale,
      ]),
    );
  }

  private pointerDistance(): number {
    const [a, b] = [...this.pointers.values()];
    return Math.hypot(a[0] - b[0], a[1] - b[1]);
  }

  private wheel(event: WheelEvent): void {
    event.preventDefault();
    const box = this.host.nativeElement.getBoundingClientRect();
    cancelAnimationFrame(this.flight);
    this.touched = true;
    this.view = this.zoomed(Math.exp(-event.deltaY * (event.ctrlKey ? 0.01 : 0.0016)), [
      event.clientX - box.left,
      event.clientY - box.top,
    ]);
    this.draw(true);
  }

  // The part of the map that neither the list nor the filters cover.
  private frame() {
    const { clientWidth: width, clientHeight: height } = this.host.nativeElement;
    return width <= NARROW
      ? { width, height, left: 30, right: 30, top: 118, bottom: height * 0.44 + 20 }
      : {
          width,
          height,
          left: (width <= 1060 ? 390 : 436) + 50,
          right: 50,
          top: 104,
          bottom: 34,
        };
  }

  private fit([west, north, east, south]: Box, maxScale = 26): View {
    const { width, height, left, right, top, bottom } = this.frame();
    const scale = Math.max(
      0.5,
      Math.min(
        maxScale,
        (width - left - right) / Math.max(1, east - west),
        (height - top - bottom) / Math.max(1, south - north),
      ),
    );
    return {
      scale,
      x: (west + east) / 2 - (left - right) / 2 / scale,
      y: (north + south) / 2 - (top - bottom) / 2 / scale,
    };
  }

  private zoomed(factor: number, around?: Point): View {
    const { width, height, left, right, top, bottom } = this.frame();
    const [x, y] = around ?? [(left + width - right) / 2, (top + height - bottom) / 2];
    const scale = clamp(this.view.scale * factor, MIN_SCALE, MAX_SCALE);
    const placeX = this.view.x + (x - width / 2) / this.view.scale;
    const placeY = this.view.y + (y - height / 2) / this.view.scale;
    return { scale, x: placeX - (x - width / 2) / scale, y: placeY - (y - height / 2) / scale };
  }

  private fly(target: View, duration: number): void {
    cancelAnimationFrame(this.flight);
    if (this.calm) {
      this.view = target;
      this.draw();
      return;
    }
    const from = { ...this.view };
    const startedAt = performance.now();
    const step = (now: number) => {
      const t = clamp((now - startedAt) / duration, 0, 1);
      const eased = easeInOut(t);
      // The width of the visible part changes evenly, so the flight does not rush up close.
      const widthFrom = 1 / from.scale;
      const widthTo = 1 / target.scale;
      const width = widthFrom * Math.pow(widthTo / widthFrom, eased);
      const part =
        Math.abs(widthTo - widthFrom) < 1e-6 ? eased : (width - widthFrom) / (widthTo - widthFrom);
      this.view = {
        scale: 1 / width,
        x: from.x + (target.x - from.x) * part,
        y: from.y + (target.y - from.y) * part,
      };
      this.draw(t < 1);
      if (t < 1) this.flight = requestAnimationFrame(step);
    };
    this.flight = requestAnimationFrame(step);
  }

  private showRoute(route: DrawnRoute | null): void {
    cancelAnimationFrame(this.drawing);
    if (route === null || route.stops.length === 0) {
      if (this.viewBefore) this.fly(this.viewBefore, 700);
      this.viewBefore = null;
      this.draw();
      return;
    }
    this.viewBefore ??= { ...this.view };
    const xs = route.line.map(([x]) => x);
    const ys = route.line.map(([, y]) => y);
    const [west, east] = [Math.min(...xs), Math.max(...xs)];
    const [north, south] = [Math.min(...ys), Math.max(...ys)];
    const margin = Math.max(4, (east - west) * 0.3, (south - north) * 0.3);
    this.fly(this.fit([west - margin, north - margin, east + margin, south + margin], 12), 700);

    const startedAt = performance.now();
    const step = (now: number) => {
      const t = this.calm ? 1 : clamp((now - startedAt) / 620, 0, 1);
      this.routePart = 1 - Math.pow(1 - t, 3);
      this.draw();
      if (t < 1) this.drawing = requestAnimationFrame(step);
    };
    this.drawing = requestAnimationFrame(step);
  }

  private draw(moving = false): void {
    const picture = untracked(this.picture);
    const host = this.host.nativeElement;
    const canvas = host.querySelector('canvas');
    if (!picture || !canvas) return;
    const fast = moving && window.matchMedia('(pointer: coarse)').matches;
    if (fast) {
      clearTimeout(this.sharpen);
      this.sharpen = window.setTimeout(() => this.draw(), 130);
    }
    const area = untracked(this.area);
    drawSerbia(canvas, picture, this.view, {
      fast,
      area: area && { center: toKm(area.center), radiusKm: area.radiusKm },
      route: untracked(this.route),
      routePart: this.routePart,
    });
    const pins = untracked(this.pins);
    host.querySelectorAll<HTMLElement>('.pin').forEach((element, index) => {
      const pin = pins[index];
      if (!pin) return;
      const [x, y] = toKm(pin.location);
      const left = (x - this.view.x) * this.view.scale + host.clientWidth / 2;
      const top = (y - this.view.y) * this.view.scale + host.clientHeight / 2;
      element.style.transform = `translate(${left.toFixed(1)}px, ${top.toFixed(1)}px)`;
    });
  }
}
