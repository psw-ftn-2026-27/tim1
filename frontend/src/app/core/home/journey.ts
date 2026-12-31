// What the scroll has reached. Everything else the journey changes is written straight to the
// elements, because it changes in every frame.
export interface JourneyState {
  phoneStep: 0 | 1 | 2;
  // '0', '1' or '2' for the shown text; '01' and '12' while one text gives way to the next.
  phoneText: string;
  downloaded: boolean;
  mapUnfolded: boolean;
  finished: boolean;
}

export const JOURNEY_START: JourneyState = {
  phoneStep: 0,
  phoneText: '0',
  downloaded: false,
  mapUnfolded: false,
  finished: false,
};

type Point = [x: number, y: number];

const NARROW = 860;
// The tip of the path is at this part of the screen's height.
const TIP_AT = 0.62;
const DASH = 16;
const GAP = 13;

const clamp = (x: number) => Math.max(0, Math.min(1, x));
const mix = (a: number, b: number, t: number) => a + (b - a) * t;
const smooth = (t: number) => t * t * (3 - 2 * t);

// The one loop behind every scroll-driven movement of the home page: the dashed path that joins the
// sections, the hills, the river, the turning phone and the unfolding map. It runs only while
// something still moves, and stops when every value has settled.
export class Journey {
  private readonly calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  private readonly values = new Map<string, number>();
  private readonly cleanups: (() => void)[] = [];
  private readonly parts;
  private state = JOURNEY_START;
  private trail: Point[] = [];
  // Where the path leaves the page and goes around the map, and where it returns.
  private mapFrom = 0;
  private mapTo = 0;
  private endY = Infinity;
  private aroundLength = 0;
  private aroundDrawn = -1;
  private mouse: Point = [0, 0];
  private running = false;
  private moving = false;
  private frame = 0;
  private lastFrameAt = 0;

  constructor(
    private readonly page: HTMLElement,
    private readonly onState: (state: JourneyState) => void,
  ) {
    const find = <T extends Element = HTMLElement>(selector: string): T => {
      const element = page.querySelector<T>(selector);
      if (!element) throw new Error(`The home page has no ${selector}.`);
      return element;
    };
    this.parts = {
      reel: find('app-tour-reel section'),
      wave: find<SVGPathElement>('.wave path'),
      phoneScene: find('[data-scene="phone"]'),
      phone: find('[data-phone]'),
      walker: find<SVGGElement>('[data-walker]'),
      download: find('[data-download]'),
      mapScene: find('[data-scene="map"]'),
      sheet: find('[data-sheet]'),
      fold: find('[data-fold]'),
      around: find<SVGSVGElement>('[data-around]'),
      game: find('[data-scene="game"]'),
      gameBoard: find('[data-game]'),
      book: find('[data-scene="book"]'),
      end: find('[data-path-end]'),
      pathAhead: find<SVGPathElement>('.path-ahead path'),
      pathDone: find('.path-done'),
      pathDoneLine: find<SVGPathElement>('.path-done path'),
      tip: find('.path-tip'),
    };
    const forest = (name: string) => find(`[data-forest="${name}"]`);
    this.forests = { far: forest('far'), near: forest('near'), map: forest('map') };
    this.hills = Array.from(page.querySelectorAll<SVGGElement>('g[data-shift]')).map((layer) => ({
      layer,
      shift: Number(layer.dataset['shift']),
      section: layer.closest<HTMLElement>('section, footer') ?? page,
    }));
    this.wavelets = Array.from(page.querySelectorAll<SVGPathElement>('[data-wavelet]'));

    const wake = () => this.wake();
    const onMouse = (event: MouseEvent) => {
      this.mouse = [
        event.clientX / window.innerWidth - 0.5,
        event.clientY / window.innerHeight - 0.5,
      ];
      this.wake();
    };
    const resized = new ResizeObserver(() => {
      this.measure();
      this.wake();
    });
    window.addEventListener('scroll', wake, { passive: true });
    window.addEventListener('mousemove', onMouse, { passive: true });
    window.addEventListener('resize', wake);
    resized.observe(page);
    this.cleanups.push(
      () => window.removeEventListener('scroll', wake),
      () => window.removeEventListener('mousemove', onMouse),
      () => window.removeEventListener('resize', wake),
      () => resized.disconnect(),
      () => cancelAnimationFrame(this.frame),
    );
    this.measure();
    this.wake();
  }

  private readonly forests: Record<'far' | 'near' | 'map', HTMLElement>;
  private readonly hills: { layer: SVGGElement; shift: number; section: HTMLElement }[];
  private readonly wavelets: SVGPathElement[];

  destroy(): void {
    this.cleanups.forEach((cleanup) => cleanup());
  }

  private wake(): void {
    if (this.running) return;
    this.running = true;
    this.lastFrameAt = performance.now();
    const step = (now: number) => {
      const elapsed = Math.min(0.05, Math.max(0, (now - this.lastFrameAt) / 1000));
      this.lastFrameAt = now;
      this.moving = false;
      this.move(elapsed);
      if (this.moving) this.frame = requestAnimationFrame(step);
      else this.running = false;
    };
    this.frame = requestAnimationFrame(step);
  }

  // Moves a named value towards its target; asks for another frame until it arrives.
  private ease(name: string, target: number, speed: number, precision: number, elapsed: number) {
    const current = this.values.get(name);
    let next = target;
    if (current !== undefined && !this.calm) {
      next = current + (target - current) * (1 - Math.exp(-speed * elapsed));
      if (Math.abs(target - next) < precision) next = target;
      else this.moving = true;
    }
    this.values.set(name, next);
    return next;
  }

  // The path is computed from the places of the elements, so it never crosses the text. On a narrow
  // screen it runs along the edge.
  private measure(): void {
    const { reel, phoneScene, mapScene, game, gameBoard, book, end } = this.parts;
    const page = this.page.getBoundingClientRect();
    const width = page.width;
    const wide = width > NARROW;
    const left = 11 / width;
    const right = 1 - left;
    const at = (element: HTMLElement, points: Point[]): Point[] => {
      const box = element.getBoundingClientRect();
      return points.map(([x, y]) => [x * width, box.top - page.top + y * box.height]);
    };

    const boardEdge = (gameBoard.getBoundingClientRect().right - page.left + 36) / width;
    const button = end.getBoundingClientRect();
    const buttonRight = button.right - page.left;
    const buttonMiddle = button.top - page.top + button.height / 2;
    const under = buttonMiddle + button.height / 2 + 16;
    const lane = wide ? 0.465 * width : right * width;

    const map = mapScene.getBoundingClientRect();
    const pinned = mapScene.querySelector('.pinned')?.getBoundingClientRect() ?? map;
    const padding = parseFloat(getComputedStyle(mapScene).paddingBottom);
    const enterX = wide ? 0.065 * width : left * width;
    const leaveX = wide ? 0.3 * width : left * width;
    this.mapFrom = map.top - page.top;
    this.mapTo = map.bottom - page.top - padding;
    this.endY = under;

    const before: Point[] = wide
      ? [
          ...at(reel, [
            [0.5, 0.02],
            [0.475, 0.45],
            [0.36, 0.86],
          ]),
          ...at(phoneScene, [
            [0.51, 0.1],
            [0.472, 0.4],
            [0.508, 0.66],
            [0.485, 0.9],
          ]),
          [enterX, this.mapFrom],
        ]
      : [
          ...at(reel, [
            [0.5, 0.01],
            [right, 0.075],
            [right, 0.8],
          ]),
          ...at(phoneScene, [
            [left, 0.008],
            [left, 0.5],
          ]),
          [enterX, this.mapFrom],
        ];
    const after: Point[] = wide
      ? [
          [leaveX, this.mapTo],
          ...at(game, [
            [boardEdge, 0.1],
            [boardEdge, 0.66],
          ]),
          ...at(book, [
            [0.46, 0],
            [0.54, 0.14],
            [0.03, 0.5],
            [0.3, 0.93],
          ]),
          [lane, buttonMiddle - 150],
        ]
      : [
          [leaveX, this.mapTo],
          ...at(game, [
            [left, 0.1],
            [left, 0.78],
          ]),
          ...at(book, [
            [right, 0.03],
            [right, 0.9],
          ]),
          [lane, buttonMiddle - 90],
        ];

    const curve = (points: Point[]) =>
      points
        .map(([x, y], index) => {
          if (index === 0) return `M${Math.round(x)} ${Math.round(y)}`;
          const [fromX, fromY] = points[index - 1];
          const bend = (y - fromY) * 0.5;
          return 'C' + [fromX, fromY + bend, x, y - bend, x, y].map(Math.round).join(' ');
        })
        .join('');
    // At the end it passes under the button and leaves the screen on the left.
    const underButton = [
      lane,
      under - 12,
      buttonRight + (wide ? 150 : 60),
      under - 4,
      buttonRight,
      under,
    ];
    const away = [buttonRight - 70, under + 5, 40, under + 14, -70, under + 74];
    const path =
      curve(before) +
      curve(after) +
      `C${underButton.map(Math.round).join(' ')}C${away.map(Math.round).join(' ')}`;
    this.parts.pathAhead.setAttribute('d', path);
    this.parts.pathDoneLine.setAttribute('d', path);

    const length = this.parts.pathAhead.getTotalLength();
    const samples = Math.ceil(length / 24);
    this.trail = Array.from({ length: samples + 1 }, (_, index) => {
      const point = this.parts.pathAhead.getPointAtLength((length * index) / samples);
      return [point.x, point.y];
    });
    this.measureAround(pinned, enterX, leaveX);
  }

  // The loop around the paper map, a smooth line through points around its edges.
  private measureAround(pinned: DOMRect, enterX: number, leaveX: number): void {
    const { sheet, around } = this.parts;
    const box = sheet.getBoundingClientRect();
    const l = box.left - pinned.left;
    const t = box.top - pinned.top;
    const w = box.width;
    const h = box.height;
    const r = l + w;
    const b = t + h;
    const mx = Math.min(38, l * 0.55);
    const my = 27;
    const cx = l + w / 2;
    const points: Point[] = [
      [enterX, 0],
      [l - mx * 1.45, t + h * 0.3],
      [l - mx * 0.8, b - h * 0.06],
      [l + w * 0.16, b + my],
      [cx, b + my * 1.15],
      [r - w * 0.12, b + my * 0.8],
      [r + mx, b - h * 0.16],
      [r + mx * 1.25, t + h * 0.4],
      [r + mx * 0.45, t - my * 0.1],
      [r - w * 0.2, t - my],
      [cx, t - my * 1.1],
      [l + w * 0.14, t - my * 0.85],
      [l - mx * 0.75, t + h * 0.12],
      [l - mx * 1.05, t + h * 0.6],
      [l - mx * 0.1, b + my * 0.7],
      [Math.max(leaveX, l + w * 0.1), b + my * 1.9],
      [leaveX, pinned.height],
    ];
    let path = `M${points[0].join(' ')}`;
    for (let index = 0; index < points.length - 1; index++) {
      const before = points[Math.max(0, index - 1)];
      const from = points[index];
      const to = points[index + 1];
      const after = points[Math.min(points.length - 1, index + 2)];
      const numbers = [
        from[0] + (to[0] - before[0]) / 6,
        from[1] + (to[1] - before[1]) / 6,
        to[0] - (after[0] - from[0]) / 6,
        to[1] - (after[1] - from[1]) / 6,
        to[0],
        to[1],
      ];
      path += `C${numbers.map((value) => value.toFixed(1)).join(' ')}`;
    }
    const lines = around.querySelectorAll('path');
    lines.forEach((line) => line.setAttribute('d', path));
    this.aroundLength = lines[1].getTotalLength();
    this.aroundDrawn = -1;
  }

  private move(elapsed: number): void {
    const height = window.innerHeight;
    const top = this.page.getBoundingClientRect().top;
    const tipY = this.movePath(elapsed, top, height);
    this.moveWave(elapsed, top, height);
    this.moveScenery(height, tipY);
    const phone = this.movePhone(elapsed, height);
    const mapUnfolded = this.moveMap(elapsed, height);

    const next: JourneyState = {
      phoneStep: phone < 0.34 ? 0 : phone < 0.68 ? 1 : 2,
      phoneText:
        phone < 0.28 ? '0' : phone < 0.41 ? '01' : phone < 0.6 ? '1' : phone < 0.73 ? '12' : '2',
      downloaded: phone > 0.24,
      mapUnfolded: this.state.mapUnfolded || mapUnfolded,
      finished: tipY > this.endY - 14,
    };
    const changed = (Object.keys(next) as (keyof JourneyState)[]).some(
      (key) => next[key] !== this.state[key],
    );
    if (changed) {
      this.state = next;
      this.onState(next);
    }
  }

  private movePath(elapsed: number, top: number, height: number): number {
    const { pathDone, tip, around } = this.parts;
    const end = this.trail[this.trail.length - 1];
    // Near the bottom of the page there is no scroll left, so the tip runs down the screen instead.
    const left = this.page.getBoundingClientRect().bottom - height;
    const tipAt = mix(1, TIP_AT, clamp(left / (height * 0.4)));
    const y = this.ease('path', Math.min(end[1] + 40, -top + height * tipAt), 9, 0.4, elapsed);
    let low = 0;
    let high = this.trail.length - 1;
    while (high - low > 1) {
      const middle = (low + high) >> 1;
      if (this.trail[middle][1] < y) low = middle;
      else high = middle;
    }
    const [fromX, fromY] = this.trail[low];
    const [toX, toY] = this.trail[high];
    const part = clamp((y - fromY) / (toY - fromY || 1));
    const tipX = mix(fromX, toX, part);
    const tipY = mix(fromY, toY, part);
    pathDone.style.height = `${Math.max(0, tipY + 3)}px`;
    tip.style.transform = `translate(${tipX}px, ${tipY}px)`;

    const aroundMap = y > this.mapFrom && y < this.mapTo;
    tip.style.opacity = aroundMap || -top < 12 ? '0' : '1';
    const drawn = clamp((y - this.mapFrom) / (this.mapTo - this.mapFrom)) * this.aroundLength;
    if (drawn !== this.aroundDrawn) {
      this.aroundDrawn = drawn;
      const done = around.querySelector<SVGPathElement>('.done');
      const dot = around.querySelector<SVGGElement>('g');
      if (done && dot) {
        // Whole dashes, then the part of the next one, then nothing.
        const dashes = Math.floor(drawn / (DASH + GAP));
        const rest = drawn - dashes * (DASH + GAP);
        const last = rest > DASH ? `${DASH} ` : `${Math.max(0.01, rest).toFixed(1)} `;
        done.style.opacity = drawn > 1 ? '1' : '0';
        done.setAttribute('stroke-dasharray', `${DASH} ${GAP} `.repeat(dashes) + `${last}99999`);
        const point = done.getPointAtLength(drawn);
        dot.setAttribute('transform', `translate(${point.x.toFixed(1)} ${point.y.toFixed(1)})`);
      }
    }
    const dot = around.querySelector<SVGGElement>('g');
    if (dot) dot.style.opacity = aroundMap ? '1' : '0';
    return y;
  }

  // The lower edge of the intro is flat until the scroll starts.
  private moveWave(elapsed: number, top: number, height: number): void {
    const scrolled = this.ease('wave', Math.max(0, -top), 7, 0.3, elapsed);
    if (scrolled > height * 1.4) return;
    const strength = this.calm ? 0 : smooth(clamp(scrolled / (height * 0.5)));
    const phase = scrolled * 0.005;
    let path = 'M-20 320';
    for (let x = -20; x <= 1620; x += 40) {
      const ripple =
        0.5 + 0.34 * Math.sin(x / 330 + phase) + 0.16 * Math.sin(x / 170 - phase * 1.3);
      path += `L${x} ${(151 - 62 * strength * ripple).toFixed(1)}`;
    }
    this.parts.wave.setAttribute('d', `${path}L1620 320Z`);
  }

  private moveScenery(height: number, tipY: number): void {
    if (this.calm) return;
    for (const { layer, shift, section } of this.hills) {
      const y = section.getBoundingClientRect().top;
      if (y > -300 && y < height + 500) {
        layer.style.transform = `translateY(${((height * 0.55 - y) * shift).toFixed(1)}px)`;
      }
    }
    this.wavelets.forEach((wavelet, index) => {
      wavelet.style.strokeDashoffset = String(-tipY * (0.35 + index * 0.12));
    });
  }

  private sceneProgress(scene: HTMLElement, height: number): number {
    const box = scene.getBoundingClientRect();
    return Math.max(-0.35, Math.min(1.15, -box.top / Math.max(1, box.height - height)));
  }

  // The phone turns through three poses while it changes sides with the text.
  private movePhone(elapsed: number, height: number): number {
    const { phoneScene, phone, download, walker } = this.parts;
    const p = this.ease('phone', this.sceneProgress(phoneScene, height), 8, 0.0004, elapsed);
    const mouseX = this.ease('mouseX', this.mouse[0], 6, 0.002, elapsed);
    const mouseY = this.ease('mouseY', this.mouse[1], 6, 0.002, elapsed);
    const toSecond = smooth(clamp((p - 0.22) / 0.26));
    const toThird = smooth(clamp((p - 0.56) / 0.24));
    const pose = (first: number, second: number, third: number) =>
      mix(mix(first, second, toSecond), third, toThird);

    const narrow = phoneScene.clientWidth <= NARROW;
    const scale = narrow ? Math.min(1, (height - 320) / 540) : Math.min(1.12, (height - 130) / 600);
    const side = toSecond - toThird;
    const place = phone.parentElement?.offsetWidth ?? 0;
    const x = narrow ? 0 : -side * (place + 72);
    const y = (narrow ? -side * 160 : 0) + (p < 0 && !this.calm ? -p * 420 : 0);
    const tilt = narrow ? 0.62 : 1;
    phone.style.transformOrigin = narrow ? '50% 0' : '50% 50%';
    let transform = `translate(${x.toFixed(1)}px, ${y.toFixed(1)}px) scale(${scale.toFixed(3)})`;
    if (!this.calm) {
      transform +=
        ` rotateX(${(pose(20, 9, 4) * tilt - mouseY * 9).toFixed(2)}deg)` +
        ` rotateY(${(pose(-32, 24, -10) * tilt + mouseX * 14).toFixed(2)}deg)` +
        ` rotateZ(${(pose(10, -5, 2) * tilt).toFixed(2)}deg)`;
      this.forests.far.style.transform = `translateX(${(-clamp(p) * 9).toFixed(2)}%)`;
      this.forests.near.style.transform = `translateX(${(-clamp(p) * 21).toFixed(2)}%)`;
    }
    phone.style.transform = transform;
    download.style.transform = `scaleX(${clamp((p + 0.04) / 0.27).toFixed(3)})`;
    walker.style.setProperty(
      'offset-distance',
      `${mix(31, 56, smooth(clamp((p - 0.3) / 0.36))).toFixed(2)}%`,
    );
    return p;
  }

  private moveMap(elapsed: number, height: number): boolean {
    const { mapScene, fold } = this.parts;
    const target = this.calm ? 1 : this.sceneProgress(mapScene, height);
    const p = this.ease('map', target, 8, 0.0004, elapsed);
    const open = smooth(clamp((p + 0.12) / 0.72));
    const angle = mix(82, 5, open);
    fold.style.setProperty('--angle', `${angle.toFixed(2)}deg`);
    const shift = (1 - Math.cos((angle * Math.PI) / 180)) * 50;
    fold.style.setProperty('--shift', `${shift.toFixed(2)}%`);
    fold.style.setProperty('--shade', mix(1, 0.35, open).toFixed(2));
    if (!this.calm) {
      this.forests.map.style.transform = `translateX(${(-clamp(p) * 10).toFixed(2)}%)`;
    }
    return open > 0.97;
  }
}
