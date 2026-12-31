import { CoordinateDto } from '../../api/exploration-api-types';

// The drawn map of Serbia: relief, rivers, forests and towns on a canvas. Its coordinates are
// kilometres from a point in the middle of the country, x to the east and y to the south.

const KM_PER_DEGREE_LAT = 111.32;
const KM_PER_DEGREE_LON = Math.cos((44.2 * Math.PI) / 180) * KM_PER_DEGREE_LAT;

export type Point = [x: number, y: number];

export interface View {
  x: number;
  y: number;
  // Pixels per kilometre.
  scale: number;
}

export interface DrawnRoute {
  line: Point[];
  stops: Point[];
}

export interface DrawOptions {
  // A coarser picture while the map moves on a phone.
  fast?: boolean;
  area?: { center: Point; radiusKm: number } | null;
  route?: DrawnRoute | null;
  // How much of the route is drawn, 0..1.
  routePart?: number;
  routeWidth?: number;
  towns?: boolean;
}

interface SerbiaData {
  srb: number[];
  ok: number[][];
  reke: [name: string, rank: number, line: number[]][];
  polja: number[][][][];
  linije: number[][][];
  drvo: number[];
  grad: [name: string, x: number, y: number, rank: number][];
}

export interface SerbiaPicture {
  border: Path2D;
  outside: Path2D;
  neighbours: Path2D;
  relief: Path2D[];
  contours: Path2D;
  rivers: { rank: number; path: Path2D }[];
  trees: number[];
  towns: SerbiaData['grad'];
  // Whether a small square is hilly, so that the forest up close stays in the same places.
  hilly: Map<string, boolean>;
}

export function toKm({ latitude, longitude }: CoordinateDto): Point {
  return [(longitude - 20.8) * KM_PER_DEGREE_LON, (44.2 - latitude) * KM_PER_DEGREE_LAT];
}

export function toCoordinate([x, y]: Point): CoordinateDto {
  return { latitude: 44.2 - y / KM_PER_DEGREE_LAT, longitude: 20.8 + x / KM_PER_DEGREE_LON };
}

// A smooth line through the known places. It is a sketch: the server does not send the real road.
export function sketchRoute(places: CoordinateDto[]): DrawnRoute {
  const stops = places.map(toKm);
  const line: Point[] = stops.slice(0, 1);
  for (let index = 1; index < stops.length; index++) {
    const from = stops[index - 1];
    const to = stops[index];
    const before = stops[index - 2] ?? from;
    const after = stops[index + 1] ?? to;
    for (let step = 1; step <= 12; step++) {
      const t = step / 12;
      const at = (axis: 0 | 1) =>
        0.5 *
        (2 * from[axis] +
          (to[axis] - before[axis]) * t +
          (2 * before[axis] - 5 * from[axis] + 4 * to[axis] - after[axis]) * t * t +
          (3 * from[axis] - before[axis] - 3 * to[axis] + after[axis]) * t * t * t);
      line.push([at(0), at(1)]);
    }
  }
  return { line, stops };
}

let picture: Promise<SerbiaPicture> | null = null;

// The data is loaded once, by the first map that needs it. After a failure the next map tries again.
export function loadSerbia(): Promise<SerbiaPicture> {
  picture ??= fetch('/data/serbia-map.json')
    .then((response) => {
      if (!response.ok) throw new Error('The map of Serbia is not available.');
      return response.json();
    })
    .then(prepare)
    .catch((failure) => {
      picture = null;
      throw failure;
    });
  return picture;
}

function prepare(data: SerbiaData): SerbiaPicture {
  const trace = (path: Path2D, line: number[], close: boolean) => {
    path.moveTo(line[0], line[1]);
    for (let index = 2; index < line.length; index += 2) path.lineTo(line[index], line[index + 1]);
    if (close) path.closePath();
  };
  const pathOf = (lines: number[][], close: boolean) => {
    const path = new Path2D();
    lines.forEach((line) => trace(path, line, close));
    return path;
  };
  const outside = new Path2D();
  outside.rect(-900, -900, 1800, 1800);
  trace(outside, data.srb, true);
  return {
    border: pathOf([data.srb], true),
    outside,
    neighbours: pathOf(data.ok, false),
    relief: data.polja.map((level) => pathOf(level.flat(), true)),
    contours: pathOf(data.linije.flat(), false),
    rivers: data.reke.map(([, rank, line]) => ({ rank, path: pathOf([line], false) })),
    trees: data.drvo,
    towns: data.grad,
    hilly: new Map(),
  };
}

// Colours of the drawing itself; the rest of the page uses tokens.
const GROUND = '#eaf1eb';
const RELIEF = ['#d6e5d9', '#bcd3c2', '#a0c1aa'];
const WATER = '#8db9b0';
const GREEN = '#123524';
const BRASS = '#c08f3a';
const WHITE = '#ffffff';

const clamp = (x: number, low: number, high: number) => Math.max(low, Math.min(high, x));

export function drawSerbia(
  canvas: HTMLCanvasElement,
  picture: SerbiaPicture,
  view: View,
  options: DrawOptions,
): void {
  const width = canvas.clientWidth;
  const height = canvas.clientHeight;
  const g = canvas.getContext('2d');
  if (!g || !width || !height) return;
  const ratio = options.fast ? 1 : Math.min(2, window.devicePixelRatio || 1);
  if (canvas.width !== Math.round(width * ratio)) canvas.width = Math.round(width * ratio);
  if (canvas.height !== Math.round(height * ratio)) canvas.height = Math.round(height * ratio);

  const { scale } = view;
  const pixel = 1 / scale;
  const originX = width / 2 - view.x * scale;
  const originY = height / 2 - view.y * scale;
  const toScreen = ([x, y]: Point): Point => [x * scale + originX, y * scale + originY];
  const useKilometres = () =>
    g.setTransform(scale * ratio, 0, 0, scale * ratio, originX * ratio, originY * ratio);
  const usePixels = () => g.setTransform(ratio, 0, 0, ratio, 0, 0);

  g.lineJoin = 'round';
  g.lineCap = 'round';
  usePixels();
  g.fillStyle = GROUND;
  g.fillRect(0, 0, width, height);

  useKilometres();
  picture.relief.forEach((level, index) => {
    g.fillStyle = RELIEF[index];
    g.fill(level, 'evenodd');
  });
  if (!options.fast) {
    g.strokeStyle = 'rgb(18 53 36 / 0.13)';
    g.lineWidth = 1.1 * pixel;
    g.stroke(picture.contours);
  }
  g.fillStyle = 'rgb(207 221 212 / 0.95)';
  g.fill(picture.outside, 'evenodd');
  g.strokeStyle = 'rgb(18 53 36 / 0.2)';
  g.lineWidth = 1.2 * pixel;
  g.stroke(picture.neighbours);

  g.strokeStyle = WATER;
  const riverWidth = clamp(0.7 + scale * 0.16, 0.8, 2.4);
  for (const { rank, path } of picture.rivers) {
    if (rank > 9 && scale < 2.6) continue;
    g.lineWidth = (rank <= 2 ? 4.4 : rank <= 7 ? 2.8 : 1.4) * riverWidth * pixel;
    g.stroke(path);
  }
  g.strokeStyle = 'rgb(255 255 255 / 0.75)';
  g.lineWidth = 7 * pixel;
  g.stroke(picture.border);
  g.strokeStyle = '#2f6a4e';
  g.lineWidth = 2.6 * pixel;
  g.stroke(picture.border);

  usePixels();
  if (scale > 1) {
    g.beginPath();
    drawTrees(g, picture, view, width, height, toScreen);
    if (scale > 7) drawForest(g, picture, view, width, height, toScreen, usePixels);
    const strength = scale > 7 ? 0.3 : clamp(0.2 + scale * 0.05, 0.25, 0.5);
    g.fillStyle = `rgb(31 81 57 / ${strength})`;
    g.fill();
  }
  if (options.area) drawArea(g, toScreen(options.area.center), options.area.radiusKm * scale);
  if (options.towns !== false) drawTowns(g, picture, scale, width, height, toScreen);
  if (options.route && (options.routePart ?? 1) > 0) {
    drawRoute(g, options.route, options.routePart ?? 1, options.routeWidth ?? 6, toScreen);
  }
}

function traceTree(g: CanvasRenderingContext2D, [x, y]: Point, size: number): void {
  g.moveTo(x, y - size * 2.3);
  g.lineTo(x + size * 0.72, y - size * 0.7);
  g.lineTo(x + size * 0.34, y - size * 0.7);
  g.lineTo(x + size * 0.9, y + size * 0.5);
  g.lineTo(x - size * 0.9, y + size * 0.5);
  g.lineTo(x - size * 0.34, y - size * 0.7);
  g.lineTo(x - size * 0.72, y - size * 0.7);
}

function drawTrees(
  g: CanvasRenderingContext2D,
  { trees }: SerbiaPicture,
  { scale }: View,
  width: number,
  height: number,
  toScreen: (point: Point) => Point,
): void {
  const size = clamp(1.6 + scale * 1.1, 2.6, 11);
  for (let index = 0; index < trees.length; index += 2) {
    if (scale < 2.4 && index % 6) continue;
    const place = toScreen([trees[index], trees[index + 1]]);
    if (place[0] < -20 || place[1] < -30 || place[0] > width + 20 || place[1] > height + 20) {
      continue;
    }
    traceTree(g, place, size);
  }
}

// Up close a denser forest grows on the hills, always in the same places.
function drawForest(
  g: CanvasRenderingContext2D,
  picture: SerbiaPicture,
  view: View,
  width: number,
  height: number,
  toScreen: (point: Point) => Point,
  usePixels: () => void,
): void {
  const cell = 1.05;
  const size = clamp(view.scale * 0.55, 5, 12);
  const firstColumn = Math.floor((view.x - width / 2 / view.scale) / cell);
  const firstRow = Math.floor((view.y - height / 2 / view.scale) / cell);
  for (let a = 0; a <= width / view.scale / cell + 1; a++) {
    for (let b = 0; b <= height / view.scale / cell + 1; b++) {
      const column = firstColumn + a;
      const row = firstRow + b;
      const random = Math.abs(Math.sin(column * 127.1 + row * 311.7) * 43758.5) % 1;
      const density = Math.sin(column * 0.31 + row * 0.17) + Math.sin(row * 0.37 - column * 0.11);
      if (random < 0.5 - density * 0.2) continue;
      const key = `${column}:${row}`;
      let hilly = picture.hilly.get(key);
      if (hilly === undefined) {
        g.setTransform(1, 0, 0, 1, 0, 0);
        const [x, y] = [(column + 0.5) * cell, (row + 0.5) * cell];
        hilly = picture.relief.some((level) => g.isPointInPath(level, x, y, 'evenodd'));
        usePixels();
        picture.hilly.set(key, hilly);
      }
      if (!hilly && random < 0.955) continue;
      traceTree(g, toScreen([(column + random) * cell, (row + ((random * 7) % 1)) * cell]), size);
    }
  }
}

function drawArea(g: CanvasRenderingContext2D, [x, y]: Point, radius: number): void {
  g.beginPath();
  g.arc(x, y, radius, 0, 7);
  g.fillStyle = 'rgb(192 143 58 / 0.12)';
  g.fill();
  g.setLineDash([14, 11]);
  g.strokeStyle = BRASS;
  g.lineWidth = 3;
  g.stroke();
  g.setLineDash([]);
  g.beginPath();
  g.arc(x, y, 7, 0, 7);
  g.fillStyle = WHITE;
  g.fill();
  g.lineWidth = 5;
  g.stroke();
}

function drawTowns(
  g: CanvasRenderingContext2D,
  { towns }: SerbiaPicture,
  scale: number,
  width: number,
  height: number,
  toScreen: (point: Point) => Point,
): void {
  for (const [name, townX, townY, rank] of towns) {
    if ((rank === 2 && scale < 1.5) || (rank === 3 && scale < 2.7)) continue;
    const [x, y] = toScreen([townX, townY]);
    if (x < -80 || y < -20 || x > width + 80 || y > height + 20) continue;
    g.font = `${rank === 1 ? '700 15px' : '600 14px'} Figtree, sans-serif`;
    g.textAlign = 'center';
    g.fillStyle = '#4a6156';
    g.beginPath();
    g.arc(x, y, 3, 0, 7);
    g.fill();
    g.strokeStyle = 'rgb(239 243 240 / 0.9)';
    g.lineWidth = 4;
    g.strokeText(name, x, y + 18);
    g.fillText(name, x, y + 18);
  }
}

function drawRoute(
  g: CanvasRenderingContext2D,
  route: DrawnRoute,
  part: number,
  lineWidth: number,
  toScreen: (point: Point) => Point,
): void {
  const line = route.line.map(toScreen);
  if (line.length > 1) {
    const lengths = line
      .slice(1)
      .map(([x, y], index) => Math.hypot(x - line[index][0], y - line[index][1]));
    let left = lengths.reduce((sum, length) => sum + length, 0) * part;
    g.beginPath();
    g.moveTo(...line[0]);
    for (let index = 0; index < lengths.length && left > 0; index++) {
      const t = Math.min(1, left / (lengths[index] || 1));
      const [fromX, fromY] = line[index];
      const [toX, toY] = line[index + 1];
      g.lineTo(fromX + (toX - fromX) * t, fromY + (toY - fromY) * t);
      left -= lengths[index];
    }
    g.strokeStyle = WHITE;
    g.lineWidth = lineWidth + 5;
    g.stroke();
    g.strokeStyle = BRASS;
    g.lineWidth = lineWidth;
    g.stroke();
  }
  route.stops.forEach((stop, index) => {
    if (part < (index / Math.max(1, route.stops.length - 1)) * 0.96) return;
    g.beginPath();
    g.arc(...toScreen(stop), 6, 0, 7);
    g.fillStyle = WHITE;
    g.fill();
    g.strokeStyle = GREEN;
    g.lineWidth = 3.5;
    g.stroke();
  });
}
