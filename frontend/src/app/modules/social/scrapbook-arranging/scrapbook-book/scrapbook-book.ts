import { Component, OnDestroy, computed, input, linkedSignal, output, signal } from '@angular/core';
import { FormField, form, maxLength } from '@angular/forms/signals';
import { PostcardPreview } from '../../../../shared/ui/postcard-preview/postcard-preview';
import { PlacementDto, ScrapbookDto, VisiblePostcardDto } from '../../api/social-api-types';
import { DrawerGrab, DrawerItem, ScrapbookDrawer } from '../scrapbook-drawer/scrapbook-drawer';

const PAGE_COUNT = 8;
const MAX_ITEMS_PER_PAGE = 8;
const MAX_TILT = 15;
const TILT_STEP = 3;
const MOVE_STEP = 2; // percent of the page, for one press of an arrow key

// The front cover, four sheets of paper with two pages each, and the back cover.
const LEAF_COUNT = 6;

// A sheet of paper is made of narrow vertical strips, so that it can bend while it turns.
const STRIP_COUNT = 24;

// The same proportions as in the .scss: one page is 46% as wide as the component and 1.3 times
// as high as it is wide.
const PAGE_WIDTH_SHARE = 0.46;
const PAGE_HEIGHT_RATIO = 1.3;

const DRAG_START = 5; // px; a shorter movement is still a click
const TURN_TIME = 850; // ms for a whole turn
const FAST_MOVE = 7; // px between two pointer events; a faster release turns the leaf at once
const EDGE_HOLD_TIME = 0.55; // seconds at the outer edge before the leaf turns

// marginX and marginY keep the center of an item so far from the edge that the item stays on the
// page (percent of the page). holdY says how far below the pointer the center of an item from the
// drawer hangs (share of the page width). sway says how strongly the item sways.
const ITEM_LOOK = {
  postcard: { marginX: 28, marginY: 20, holdY: 0.16, sway: 1 },
  note: { marginX: 19, marginY: 13, holdY: 0.08, sway: 0.45 },
  sticker: { marginX: 11, marginY: 9, holdY: 0, sway: 0 },
};

// One item of the book, whatever its type. The id serves only this component.
interface ScrapbookItem extends DrawerItem, PlacementDto {
  id: number;
}

// A leaf has two faces; page is 0 for a cover and for its inner side.
interface Face {
  side: 'front' | 'back';
  look: 'cover' | 'lining' | 'page';
  page: number;
}

// The leaf that is turning. It follows the pointer until it is released, and then a CSS
// transition brings it to the angle. An angle of 0 is the right side, 180 the left one. lean says
// to which side the paper bends: 1 when it is pulled to the left, -1 to the right, 0 for a cover.
interface Flip {
  leaf: number;
  angle: number;
  lean: number;
  released: boolean;
  fromRest: boolean;
  time: number;
}

// Where the pointer was pressed. Without an item, the user holds the paper of the book.
interface Press {
  x: number;
  y: number;
  item: ScrapbookItem | null;
  isNew: boolean;
}

// How the user holds the paper: which side, how far from the spine and how fast it moves.
interface PaperGrip {
  startAngle: number;
  distance: number;
  speed: number;
}

// The item in the user's hand. left and top are its center, in px inside the component; offset is
// the distance from that center to the pointer.
interface Carried {
  item: ScrapbookItem;
  isNew: boolean;
  offsetX: number;
  offsetY: number;
  left: number;
  top: number;
}

// Where the open book lies in the window, in px.
interface BookArea {
  left: number;
  top: number;
  spine: number;
  pageWidth: number;
  pageHeight: number;
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

function isPage(page: number): boolean {
  return page >= 1 && page <= PAGE_COUNT;
}

function isCoverLeaf(leaf: number): boolean {
  return leaf === 0 || leaf === LEAF_COUNT - 1;
}

// The middle of every strip, as a share of the page width counted from the spine.
function makeStrips(): number[] {
  const strips: number[] = [];
  for (let strip = 0; strip < STRIP_COUNT; strip++) {
    strips.push((strip + 0.5) / STRIP_COUNT);
  }
  return strips;
}

function makeLeaves(): Face[][] {
  const leaves: Face[][] = [];
  for (let leaf = 0; leaf < LEAF_COUNT; leaf++) {
    leaves.push([makeFace('front', leaf * 2 - 1), makeFace('back', leaf * 2)]);
  }
  return leaves;
}

// Counting two pages per leaf gives -1 and 10 for the covers, 0 and 9 for their inner sides.
function makeFace(side: 'front' | 'back', number: number): Face {
  if (isPage(number)) {
    return { side, look: 'page', page: number };
  }
  const isCover = number < 0 || number > PAGE_COUNT + 1;
  return { side, look: isCover ? 'cover' : 'lining', page: 0 };
}

// The server keeps three lists; the book works with one, because all items move the same way.
function toItems(scrapbook: ScrapbookDto): ScrapbookItem[] {
  const empty = { postcardId: '', text: '', color: 'Yellow', kind: 'Compass' } as const;
  const items: Omit<ScrapbookItem, 'id'>[] = [
    ...scrapbook.postcards.map((postcard) => ({
      ...empty,
      type: 'postcard' as const,
      postcardId: postcard.postcardId,
      ...postcard.placement,
    })),
    ...scrapbook.notes.map((note) => ({
      ...empty,
      type: 'note' as const,
      text: note.text,
      color: note.color,
      ...note.placement,
    })),
    ...scrapbook.stickers.map((sticker) => ({
      ...empty,
      type: 'sticker' as const,
      kind: sticker.kind,
      ...sticker.placement,
    })),
  ];
  return items.map((item, index) => ({ ...item, id: index + 1 }));
}

function toScrapbook(items: ScrapbookItem[]): ScrapbookDto {
  return {
    postcards: items
      .filter((item) => item.type === 'postcard')
      .map((item) => ({ postcardId: item.postcardId, placement: toPlacement(item) })),
    notes: items
      .filter((item) => item.type === 'note')
      .map((item) => ({ text: item.text, color: item.color, placement: toPlacement(item) })),
    stickers: items
      .filter((item) => item.type === 'sticker')
      .map((item) => ({ kind: item.kind, placement: toPlacement(item) })),
  };
}

function toPlacement(item: ScrapbookItem): PlacementDto {
  return { page: item.page, x: item.x, y: item.y, tilt: item.tilt, layer: item.layer };
}

// Shows a scrapbook as a book with pages that turn. With editing on, it also shows the drawer and
// lets the user arrange the items; every change is reported through (arranged), nothing is saved.
@Component({
  imports: [FormField, PostcardPreview, ScrapbookDrawer],
  selector: 'app-scrapbook-book',
  styleUrl: './scrapbook-book.scss',
  templateUrl: './scrapbook-book.html',
})
export class ScrapbookBook implements OnDestroy {
  // The saved scrapbook. A new value replaces everything the user has arranged.
  readonly scrapbook = input.required<ScrapbookDto>();
  readonly ownerName = input.required<string>();
  // Null while the postcards are not available; empty frames are shown in their places.
  readonly postcards = input.required<VisiblePostcardDto[] | null>();
  // The photo of a postcard is at {photoBaseUrl}/{postcardId}/photo.
  readonly photoBaseUrl = input.required<string>();
  readonly editing = input(false);

  readonly arranged = output<ScrapbookDto>();

  protected readonly leaves = makeLeaves();
  protected readonly strips = makeStrips();
  protected readonly pageCount = PAGE_COUNT;

  // ---------- the book ----------

  // How many leaves lie on the left side: 0 is a closed book, LEAF_COUNT is a book turned to its
  // back. Editing starts on the first page.
  protected readonly turned = linkedSignal<number>(() => (this.editing() ? 1 : 0));
  protected readonly flip = signal<Flip | null>(null);

  private readonly leftPage = computed(() => (this.turned() - 1) * 2);
  private readonly rightPage = computed(() => this.turned() * 2 - 1);

  protected readonly atStart = computed(() => this.turned() === 0);
  protected readonly atEnd = computed(() => this.turned() === LEAF_COUNT);

  // A closed book is half a page off the center, so it moves while a cover turns. The value is in
  // page widths.
  protected readonly shift = computed(() => {
    const flip = this.flip();
    if (flip?.leaf === 0) {
      return -0.5 * (1 - flip.angle / 180);
    }
    if (flip?.leaf === LEAF_COUNT - 1) {
      return 0.5 * (flip.angle / 180);
    }
    if (this.atStart()) {
      return -0.5;
    }
    return this.atEnd() ? 0.5 : 0;
  });

  // The paper is darkest when the leaf stands upright.
  protected readonly shade = computed(() => {
    const angle = this.flip()?.angle ?? 0;
    return Math.sin((angle * Math.PI) / 180) * 0.16;
  });

  // ---------- the items ----------

  protected readonly items = linkedSignal(() => toItems(this.scrapbook()));
  protected readonly carried = signal<Carried | null>(null);
  protected readonly swing = signal(0);
  // The item that was just put down; it plays its landing animation.
  protected readonly landedId = signal<number | null>(null);
  protected readonly enlarged = signal<VisiblePostcardDto | null>(null);

  private readonly selectedId = signal<number | null>(null);
  protected readonly selected = computed(
    () => this.items().find((item) => item.id === this.selectedId()) ?? null,
  );

  protected readonly usedPostcardIds = computed(() =>
    this.items()
      .filter((item) => item.type === 'postcard')
      .map((item) => item.postcardId),
  );

  // The page the user last worked on. While it is not open, the right page is used, and at the end
  // of the book the left one. 0 means that no page is open.
  private readonly chosenPage = signal(0);
  protected readonly targetPage = computed(() => {
    if (this.isOpen(this.chosenPage())) {
      return this.chosenPage();
    }
    if (isPage(this.rightPage())) {
      return this.rightPage();
    }
    return isPage(this.leftPage()) ? this.leftPage() : 0;
  });

  private readonly noteModel = linkedSignal(() => ({ text: this.selected()?.text ?? '' }));
  protected readonly noteForm = form(this.noteModel, (path) => {
    maxLength(path.text, 120);
  });

  private readonly message = signal('');
  protected readonly hint = computed(() => {
    if (this.message() !== '') {
      return this.message();
    }
    if (this.atStart()) {
      return 'Click the cover or drag it to open the scrapbook.';
    }
    if (this.atEnd()) {
      return 'The end of the scrapbook. Drag the cover back.';
    }
    if (this.editing()) {
      return `Drag an item from the drawer, or click it to put it on page ${this.targetPage()}. Hold an item at the outer edge to turn the page.`;
    }
    return 'Drag the paper, click a corner or use the arrows.';
  });

  // Plain fields: they change many times in a second and the template does not read them.
  private press: Press | null = null;
  private grip: PaperGrip | null = null;
  // True after a press became a drag, because the browser may still report a click at its end.
  private dragged = false;
  private frame = 0;
  private lastFrameTime = 0;
  private swingSpeed = 0;
  private swingTarget = 0;
  // Which outer edge the carried item is held at: -1 left, 1 right, 0 none.
  private edge = 0;
  private edgeTime = 0;

  ngOnDestroy(): void {
    cancelAnimationFrame(this.frame);
  }

  // ---------- what the template asks ----------

  protected isOpen(page: number): boolean {
    return isPage(page) && (page === this.leftPage() || page === this.rightPage());
  }

  protected itemsOn(page: number): ScrapbookItem[] {
    return this.items().filter((item) => item.page === page);
  }

  protected leafAngle(leaf: number): number {
    const flip = this.flip();
    if (flip?.leaf === leaf) {
      return flip.angle;
    }
    return leaf < this.turned() ? 180 : 0;
  }

  protected isCover(leaf: number): boolean {
    return isCoverLeaf(leaf);
  }

  protected leafLean(leaf: number): number {
    const flip = this.flip();
    return flip?.leaf === leaf ? flip.lean : 0;
  }

  // Where a point of a page lies on its leaf, counted from the spine. The back page is seen from
  // the other side, so there the spine is on its right.
  protected fromSpine(side: 'front' | 'back', x: number): number {
    return side === 'front' ? x / 100 : 1 - x / 100;
  }

  // The turning leaf is over all others. On the left the last turned leaf is on top, on the right
  // the first one.
  protected leafOrder(leaf: number): number {
    if (this.flip()?.leaf === leaf) {
      return LEAF_COUNT + 1;
    }
    return leaf < this.turned() ? leaf + 1 : LEAF_COUNT - leaf;
  }

  // The turning leaf throws a shadow on the two pages it opens and covers. Bent paper gets its own
  // shade from the .scss, so here only a cover is shaded while it turns.
  protected isShaded(leaf: number, side: 'front' | 'back'): boolean {
    const flip = this.flip();
    if (flip === null) {
      return false;
    }
    return (
      (leaf === flip.leaf && isCoverLeaf(leaf)) ||
      (leaf === flip.leaf + 1 && side === 'front') ||
      (leaf === flip.leaf - 1 && side === 'back')
    );
  }

  protected postcardOf(item: ScrapbookItem): VisiblePostcardDto | null {
    return this.postcards()?.find((postcard) => postcard.id === item.postcardId) ?? null;
  }

  protected photoUrl(postcard: VisiblePostcardDto): string | null {
    return postcard.hasPhoto ? `${this.photoBaseUrl()}/${postcard.id}/photo` : null;
  }

  protected itemLabel(item: ScrapbookItem): string {
    if (item.type === 'postcard') {
      return `Postcard ${this.postcardOf(item)?.tourName ?? 'that could not be loaded'}`;
    }
    return item.type === 'note' ? `Note: ${item.text}` : `Sticker ${item.kind}`;
  }

  // While editing every item can be selected; otherwise only a postcard can be enlarged.
  protected isClickable(item: ScrapbookItem): boolean {
    return this.editing() || (item.type === 'postcard' && this.postcardOf(item) !== null);
  }

  // ---------- turning the pages ----------

  protected turn(direction: 1 | -1): void {
    this.finishTurn();
    const leaf = direction === 1 ? this.turned() : this.turned() - 1;
    if (leaf < 0 || leaf >= LEAF_COUNT) {
      return;
    }
    this.clearSelection();
    const isRight = direction === 1;
    this.releaseLeaf(leaf, isRight ? 0 : 180, isRight ? 180 : 0, true);
  }

  protected turnFromCorner(side: 'front' | 'back'): void {
    if (!this.dragged) {
      this.turn(side === 'front' ? 1 : -1);
    }
  }

  // Lets the leaf fall to one side. With switched-off animations there is no transition to wait
  // for, so the turn ends at once.
  private releaseLeaf(leaf: number, from: number, to: number, fromRest: boolean): void {
    const distance = Math.abs(to - from);
    const time = Math.max(180, (TURN_TIME * distance) / 180);
    const lean = this.flip()?.lean ?? this.leanFrom(leaf, from);
    this.flip.set({ leaf, angle: to, lean, released: true, fromRest, time });
    if (distance < 1 || this.animationsAreOff()) {
      this.finishTurn();
    }
  }

  private leanFrom(leaf: number, angle: number): number {
    if (isCoverLeaf(leaf)) {
      return 0;
    }
    return angle < 90 ? 1 : -1;
  }

  protected leafTransitionEnded(event: TransitionEvent): void {
    // Transitions of the items inside the leaf arrive here too.
    if (event.target === event.currentTarget) {
      this.finishTurn();
    }
  }

  private finishTurn(): void {
    const flip = this.flip();
    if (flip !== null) {
      this.turned.set(flip.angle > 90 ? flip.leaf + 1 : flip.leaf);
      this.flip.set(null);
    }
  }

  private animationsAreOff(): boolean {
    return matchMedia('(prefers-reduced-motion: reduce)').matches;
  }

  // The first move after the paper was pressed decides which leaf turns.
  private startPaperDrag(press: Press, area: BookArea): void {
    const isLeft = press.x < area.spine;
    const leaf = isLeft ? this.turned() - 1 : this.turned();
    if (leaf < 0 || leaf >= LEAF_COUNT) {
      this.press = null;
      return;
    }
    this.clearSelection();
    this.grip = {
      startAngle: isLeft ? 180 : 0,
      distance: Math.max(0.3, Math.abs(press.x - area.spine) / area.pageWidth),
      speed: 0,
    };
    this.flip.set({
      leaf,
      angle: this.grip.startAngle,
      lean: this.leanFrom(leaf, this.grip.startAngle),
      released: false,
      fromRest: false,
      time: 0,
    });
  }

  private dragPaper(event: PointerEvent, press: Press, area: BookArea): void {
    const flip = this.flip();
    const grip = this.grip;
    if (flip === null || grip === null) {
      return;
    }
    grip.speed = 0.6 * grip.speed + 0.4 * event.movementX;
    const angle = isCoverLeaf(flip.leaf)
      ? this.coverAngle(event.clientX - press.x, grip, area)
      : this.paperAngle(event.clientX, grip, area);
    this.flip.set({ ...flip, angle });
  }

  // The whole book moves while a cover turns, so the angle follows the distance of the pointer.
  private coverAngle(distance: number, grip: PaperGrip, area: BookArea): number {
    return clamp(grip.startAngle - (distance / (area.pageWidth * 1.5)) * 180, 0, 180);
  }

  // The point of the paper the user holds stays under the pointer.
  private paperAngle(pointerX: number, grip: PaperGrip, area: BookArea): number {
    const fromSpine = (pointerX - area.spine) / area.pageWidth;
    return (Math.acos(clamp(fromSpine / grip.distance, -1, 1)) * 180) / Math.PI;
  }

  private releasePaper(): void {
    const flip = this.flip();
    if (flip === null || flip.released) {
      return;
    }
    const speed = this.grip?.speed ?? 0;
    const isFast = Math.abs(speed) > FAST_MOVE;
    const goesLeft = isFast ? speed < 0 : flip.angle > 90;
    this.releaseLeaf(flip.leaf, flip.angle, goesLeft ? 180 : 0, false);
  }

  // ---------- the pointer ----------

  protected pressPaper(event: PointerEvent): void {
    this.startPress(event, null, false);
  }

  protected pressItem(event: PointerEvent, item: ScrapbookItem): void {
    // While viewing, an item is a part of the paper and the page turns by it.
    if (this.editing()) {
      event.stopPropagation();
      this.startPress(event, item, false);
    }
  }

  protected pressSupply(grab: DrawerGrab): void {
    this.startPress(grab.event, this.newItem(grab.item), true);
  }

  private startPress(event: PointerEvent, item: ScrapbookItem | null, isNew: boolean): void {
    if (event.button !== 0 || !event.isPrimary) {
      return;
    }
    this.finishTurn();
    this.dragged = false;
    this.press = { x: event.clientX, y: event.clientY, item, isNew };
  }

  protected movePointer(event: PointerEvent): void {
    const press = this.press;
    if (press === null || !event.isPrimary) {
      return;
    }
    const area = this.bookArea(event);
    if (!this.dragged) {
      const distance = Math.hypot(event.clientX - press.x, event.clientY - press.y);
      if (distance <= DRAG_START) {
        return;
      }
      this.dragged = true;
      // From here all pointer events come to this component, even outside of it.
      (event.currentTarget as HTMLElement).setPointerCapture(event.pointerId);
      if (press.item === null) {
        this.startPaperDrag(press, area);
      } else {
        this.startCarrying(press, press.item, area, event.timeStamp);
      }
    }
    if (this.carried() !== null) {
      this.carry(event, area);
    } else {
      this.dragPaper(event, press, area);
    }
  }

  protected releasePointer(event: PointerEvent): void {
    const press = this.press;
    if (press === null || !event.isPrimary) {
      return;
    }
    this.press = null;
    if (this.carried() !== null) {
      this.drop(this.bookArea(event));
    } else if (this.dragged) {
      this.releasePaper();
    } else if (press.item === null) {
      this.clickPaper(event);
    }
  }

  // The browser took the pointer over (for scrolling, for example): everything goes back.
  protected cancelPointer(): void {
    this.press = null;
    this.stopCarrying();
    this.releasePaper();
  }

  private clickPaper(event: PointerEvent): void {
    if (this.atStart()) {
      this.turn(1);
    } else if (this.atEnd()) {
      this.turn(-1);
    } else if (this.editing()) {
      const isLeft = event.clientX < this.bookArea(event).spine;
      this.choosePage(isLeft ? this.leftPage() : this.rightPage());
    }
  }

  // The book is centered at the top of the component, so its place follows from the component's.
  private bookArea(event: PointerEvent): BookArea {
    const desk = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const pageWidth = desk.width * PAGE_WIDTH_SHARE;
    return {
      left: desk.left,
      top: desk.top,
      spine: desk.left + desk.width / 2 + this.shift() * pageWidth,
      pageWidth,
      pageHeight: pageWidth * PAGE_HEIGHT_RATIO,
    };
  }

  // ---------- carrying an item ----------

  private startCarrying(press: Press, item: ScrapbookItem, area: BookArea, now: number): void {
    this.clearSelection();
    const center = this.centerOf(item, area);
    const holdY = ITEM_LOOK[item.type].holdY * area.pageWidth;
    this.carried.set({
      item,
      isNew: press.isNew,
      offsetX: press.isNew ? 0 : press.x - center.x,
      offsetY: press.isNew ? -holdY : press.y - center.y,
      left: 0,
      top: 0,
    });
    this.swing.set(0);
    this.swingSpeed = 40 * ITEM_LOOK[item.type].sway;
    this.swingTarget = 0;
    this.edge = 0;
    this.edgeTime = 0;
    this.lastFrameTime = now;
    this.frame = requestAnimationFrame((next) => this.animateCarried(next));
  }

  private centerOf(item: ScrapbookItem, area: BookArea): { x: number; y: number } {
    const pageLeft = item.page === this.leftPage() ? area.spine - area.pageWidth : area.spine;
    return {
      x: pageLeft + (item.x / 100) * area.pageWidth,
      y: area.top + (item.y / 100) * area.pageHeight,
    };
  }

  private carry(event: PointerEvent, area: BookArea): void {
    const carried = this.carried();
    if (carried === null) {
      return;
    }
    this.carried.set({
      ...carried,
      left: event.clientX - carried.offsetX - area.left,
      top: event.clientY - carried.offsetY - area.top,
    });
    // The item hangs from its pin, so its lower part stays behind the movement.
    const push = event.movementX * 1.5 * ITEM_LOOK[carried.item.type].sway;
    this.swingTarget = clamp(this.swingTarget + push, -26, 26);
    this.edge = this.edgeUnder(event, area);
  }

  private edgeUnder(event: PointerEvent, area: BookArea): number {
    const fromSpine = (event.clientX - area.spine) / area.pageWidth;
    const isBeside = event.clientY > area.top && event.clientY < area.top + area.pageHeight;
    if (!isBeside || Math.abs(fromSpine) < 0.97 || Math.abs(fromSpine) > 1.14) {
      return 0;
    }
    return fromSpine > 0 ? 1 : -1;
  }

  // Runs on every frame while an item is carried: it sways the item and measures how long the
  // item is held at the edge.
  private animateCarried(now: number): void {
    const seconds = Math.max(0, now - this.lastFrameTime) / 1000;
    this.lastFrameTime = now;
    if (!this.animationsAreOff()) {
      // After a slow frame a shorter step keeps the pendulum calm.
      this.sway(Math.min(0.032, seconds));
    }
    this.turnAtEdge(seconds);
    this.frame = requestAnimationFrame((next) => this.animateCarried(next));
  }

  // A pendulum: a spring pulls the angle to the target, and friction calms it down.
  private sway(seconds: number): void {
    const pull = -88 * (this.swing() - this.swingTarget) - 6 * this.swingSpeed;
    this.swingSpeed += pull * seconds;
    this.swing.set(this.swing() + this.swingSpeed * seconds);
    this.swingTarget *= 0.86;
  }

  private turnAtEdge(seconds: number): void {
    if (this.edge === 0 || this.flip() !== null) {
      this.edgeTime = 0;
      return;
    }
    this.edgeTime += seconds;
    if (this.edgeTime < EDGE_HOLD_TIME) {
      return;
    }
    this.edgeTime = 0;
    // The covers stay open while an item is carried.
    if (this.edge === 1 && this.turned() < LEAF_COUNT - 1) {
      this.turn(1);
    } else if (this.edge === -1 && this.turned() > 1) {
      this.turn(-1);
    }
  }

  private drop(area: BookArea): void {
    const carried = this.carried();
    if (carried === null) {
      return;
    }
    this.stopCarrying();
    this.finishTurn();
    const fromSpine = carried.left + area.left - area.spine;
    const isLeft = fromSpine < 0;
    const page = isLeft ? this.leftPage() : this.rightPage();
    const isOnPage =
      isPage(page) &&
      Math.abs(fromSpine) < area.pageWidth &&
      carried.top > 0 &&
      carried.top < area.pageHeight;
    if (!isOnPage || this.isFull(page, carried.item)) {
      // The item was never taken out of the list, so it is back in its place or in the drawer.
      this.landedId.set(carried.item.id);
      return;
    }
    const fromLeft = isLeft ? fromSpine + area.pageWidth : fromSpine;
    const x = (fromLeft / area.pageWidth) * 100;
    const y = (carried.top / area.pageHeight) * 100;
    this.putOnPage({ ...carried.item, page, x, y });
  }

  private stopCarrying(): void {
    cancelAnimationFrame(this.frame);
    this.carried.set(null);
  }

  // ---------- arranging the items ----------

  // A click or a key in the drawer, instead of dragging.
  protected addFromDrawer(drawerItem: DrawerItem): void {
    if (this.dragged) {
      return;
    }
    this.finishTurn();
    const page = this.targetPage();
    if (page === 0) {
      this.message.set('Open the scrapbook on a page first.');
      return;
    }
    const item = this.newItem(drawerItem);
    if (!this.isFull(page, item)) {
      this.putOnPage({ ...item, page });
    }
  }

  private newItem(drawerItem: DrawerItem): ScrapbookItem {
    const highestId = Math.max(0, ...this.items().map((item) => item.id));
    const tilt = Math.round(Math.random() * 12 - 6);
    return { ...drawerItem, id: highestId + 1, page: 0, x: 50, y: 50, tilt, layer: 0 };
  }

  private isFull(page: number, item: ScrapbookItem): boolean {
    const others = this.itemsOn(page).filter((other) => other.id !== item.id);
    if (others.length < MAX_ITEMS_PER_PAGE) {
      return false;
    }
    this.message.set(`Page ${page} already has ${MAX_ITEMS_PER_PAGE} items.`);
    return true;
  }

  // An item put on a page lies over everything that is already there.
  private putOnPage(item: ScrapbookItem): void {
    const highestLayer = Math.max(0, ...this.itemsOn(item.page).map((other) => other.layer));
    const placed = this.keepOnPaper({ ...item, layer: highestLayer + 1 });
    const isInBook = this.items().some((other) => other.id === item.id);
    if (isInBook) {
      this.replaceItem(placed);
    } else {
      this.items.set([...this.items(), placed]);
      this.reportChange();
    }
    this.message.set('');
    this.chosenPage.set(item.page);
    this.selectedId.set(item.id);
    this.landedId.set(item.id);
  }

  private keepOnPaper(item: ScrapbookItem): ScrapbookItem {
    const { marginX, marginY } = ITEM_LOOK[item.type];
    return {
      ...item,
      x: clamp(item.x, marginX, 100 - marginX),
      y: clamp(item.y, marginY, 100 - marginY),
    };
  }

  private replaceItem(changed: ScrapbookItem): void {
    this.items.set(this.items().map((item) => (item.id === changed.id ? changed : item)));
    this.reportChange();
  }

  private reportChange(): void {
    this.arranged.emit(toScrapbook(this.items()));
  }

  protected tilt(item: ScrapbookItem, direction: 1 | -1): void {
    const tilt = clamp(item.tilt + direction * TILT_STEP, -MAX_TILT, MAX_TILT);
    this.replaceItem({ ...item, tilt });
  }

  protected moveToPage(item: ScrapbookItem, page: number): void {
    if (this.isFull(page, item)) {
      return;
    }
    this.finishTurn();
    if (!this.isOpen(page)) {
      this.turn(page > item.page ? 1 : -1);
    }
    this.putOnPage({ ...item, page });
  }

  protected takeOff(item: ScrapbookItem): void {
    this.clearSelection();
    this.items.set(this.items().filter((other) => other.id !== item.id));
    this.reportChange();
  }

  protected noteTyped(item: ScrapbookItem): void {
    this.replaceItem({ ...item, text: this.noteForm.text().value() });
  }

  // ---------- selecting and enlarging ----------

  protected choosePage(page: number): void {
    this.clearSelection();
    this.chosenPage.set(page);
  }

  protected isSelected(item: ScrapbookItem): boolean {
    return this.selectedId() === item.id;
  }

  protected clickItem(item: ScrapbookItem): void {
    if (!this.dragged) {
      this.activate(item);
    }
  }

  private activate(item: ScrapbookItem): void {
    if (this.editing()) {
      this.message.set('');
      this.chosenPage.set(item.page);
      this.selectedId.set(item.id);
    } else if (item.type === 'postcard') {
      this.enlarged.set(this.postcardOf(item));
    }
  }

  private clearSelection(): void {
    this.selectedId.set(null);
    this.enlarged.set(null);
    this.message.set('');
  }

  // ---------- the keyboard ----------

  // A key press starts something new, so an earlier drag no longer matters for the next click.
  protected keyPressed(): void {
    this.dragged = false;
  }

  protected bookKey(event: KeyboardEvent): void {
    if (event.key === 'ArrowRight') {
      this.turn(1);
    } else if (event.key === 'ArrowLeft') {
      this.turn(-1);
    } else if (event.key === 'Escape') {
      this.enlarged.set(null);
    } else {
      return;
    }
    event.preventDefault();
  }

  protected itemKey(event: KeyboardEvent, item: ScrapbookItem): void {
    // The item keeps the focus after its page is turned away; the keys then belong to the book.
    if (!this.isOpen(item.page)) {
      return;
    }
    if (event.key === 'Enter' || event.key === ' ') {
      this.activate(item);
    } else if (this.editing() && event.key === 'Delete') {
      this.takeOff(item);
    } else if (this.editing() && event.key.startsWith('Arrow')) {
      this.moveByKey(event.key, item);
      // The same keys turn the pages when no item is in focus.
      event.stopPropagation();
    } else {
      return;
    }
    event.preventDefault();
  }

  private moveByKey(key: string, item: ScrapbookItem): void {
    this.activate(item);
    let { x, y } = item;
    if (key === 'ArrowLeft') {
      x -= MOVE_STEP;
    } else if (key === 'ArrowRight') {
      x += MOVE_STEP;
    } else if (key === 'ArrowUp') {
      y -= MOVE_STEP;
    } else {
      y += MOVE_STEP;
    }
    this.replaceItem(this.keepOnPaper({ ...item, x, y }));
  }
}
