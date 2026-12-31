import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Map, type MapPin, type MapRouteMode } from '../../../../shared/ui/map/map';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { formatLength } from '../../../../shared/util/format-length';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  KeypointDto,
  MeasuredTransportTimeDto,
  StorypointDto,
  TourDto,
} from '../../api/exploration-api-types';
import { LegStory, type LegStorySection } from '../leg-story/leg-story';
import { StorypointList } from '../storypoint-list/storypoint-list';
import { TourAuthoring } from '../tour-authoring';

// A tour needs at least this many keypoints to be published (the server checks it on Publish).
const KEYPOINTS_TO_PUBLISH = 2;

// A section open in the list of keypoints: one of a leg's, or the confirmation of removing a
// keypoint or a storypoint.
interface OpenSection {
  kind: LegStorySection | 'keypoint-removal' | 'storypoint-removal';
  // The storypoint for its removal, the keypoint for every other section.
  itemId: string;
}

@Component({
  imports: [FormField, LegStory, Map, ProtectedImage, RouterLink, StorypointList],
  selector: 'app-edit-tour',
  styleUrl: './edit-tour.scss',
  templateUrl: './edit-tour.html',
})
export class EditTour {
  protected readonly modes: MapRouteMode[] = ['Walking', 'Bicycle', 'Car'];
  protected readonly keypointsToPublish = KEYPOINTS_TO_PUBLISH;
  protected readonly formatLength = formatLength;

  private readonly tourAuthoring = inject(TourAuthoring);

  readonly id = input.required<string>();

  protected readonly tour = httpResource<TourDto>(() => `/api/exploration/tours/mine/${this.id()}`);

  protected readonly keypoints = httpResource<KeypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/keypoints`,
  );

  protected readonly storypoints = httpResource<StorypointDto[]>(
    () => `/api/exploration/tours/${this.id()}/storypoints`,
  );

  // The buyers of a published tour keep its keypoints and stories, so then nothing can be removed.
  private readonly removalAllowed = httpResource<boolean>(
    () => `/api/exploration/tours/mine/${this.id()}/removal-allowed`,
  );
  protected readonly removable = computed(
    () => this.removalAllowed.hasValue() && this.removalAllowed.value(),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The route mode only changes the line on the map; the saved length is always the walking one.
  protected readonly routeForm = form(signal({ mode: 'Walking' as MapRouteMode }));

  // Only the keypoints: the route, the number of keypoints and the measuring depend on these pins.
  protected readonly pins = computed<MapPin[]>(() =>
    this.keypoints.hasValue()
      ? this.keypoints.value().map((k, index) => ({
          ...k.location,
          kind: 'keypoint' as const,
          number: index + 1,
          label: k.name,
        }))
      : [],
  );

  protected readonly routeRequest = computed(() => ({
    points: this.pins(),
    mode: this.routeForm.mode().value(),
  }));

  // What the map shows: the keypoints and the storypoints with their circles; a storypoint has the
  // number of its keypoint. The map fits its view to the first pins it gets, so it gets none until
  // both lists have loaded for the first time.
  // A later reload keeps the old values, and so the old pins, until the new ones arrive.
  protected readonly mapPins = computed<MapPin[]>(() => {
    if (this.storypoints.status() === 'loading') {
      return [];
    }
    const storypoints = this.storypoints.hasValue() ? this.storypoints.value() : [];
    const keypointIds = this.keypoints.hasValue() ? this.keypoints.value().map((k) => k.id) : [];
    return this.keypoints.hasValue()
      ? [
          ...this.pins(),
          ...storypoints.map((storypoint): MapPin => ({
            ...storypoint.location,
            kind: storypoint.kind === 'AtKeypoint' ? 'storypoint' : 'way-storypoint',
            number: keypointIds.indexOf(storypoint.keypointId) + 1,
            label: `${storypoint.name} · ${storypoint.kind === 'AtKeypoint' ? 'At the keypoint' : 'On the way to the keypoint'}`,
            radiusMeters: storypoint.radiusMeters,
          })),
        ]
      : [];
  });

  // The storypoints of the keypoint: first those on the way to it, then those at it. They
  // disappear together with it.
  protected storypointsOf(keypoint: KeypointDto): StorypointDto[] {
    if (!this.storypoints.hasValue()) return [];
    const own = this.storypoints.value().filter((s) => s.keypointId === keypoint.id);
    return [
      ...own.filter((s) => s.kind === 'OnTheWay'),
      ...own.filter((s) => s.kind === 'AtKeypoint'),
    ];
  }

  protected imageUrl(keypoint: KeypointDto): string {
    return `/api/exploration/tours/${this.id()}/keypoints/${keypoint.id}/image`;
  }

  // One signal for all the sections in the list, so at most one is open.
  protected readonly openSection = signal<OpenSection | null>(null);

  // Why the server refused to save the story in the open form. While it is set the page loads
  // nothing again, because a fresh list could take away the form with the author's text.
  protected readonly storyError = signal<string | null>(null);

  protected legName(list: KeypointDto[], keypoint: KeypointDto): string {
    const position = list.indexOf(keypoint);
    return position === 0
      ? `Way to ${keypoint.name}`
      : `${list[position - 1]!.name} → ${keypoint.name}`;
  }

  // Removing a keypoint deletes the story of the leg to it and of the leg from it to the next
  // one. Returns the keypoints those legs lead to, without the legs that have no story.
  protected legsLosingStory(list: KeypointDto[], keypoint: KeypointDto): KeypointDto[] {
    const position = list.indexOf(keypoint);
    return list.slice(position, position + 2).filter((k) => k.legStory !== null);
  }

  protected isOpen(kind: OpenSection['kind'], item: KeypointDto | StorypointDto): boolean {
    const open = this.openSection();
    return open !== null && open.kind === kind && open.itemId === item.id;
  }

  protected legSection(keypoint: KeypointDto): LegStorySection | null {
    if (this.isOpen('form', keypoint)) {
      return 'form';
    }
    return this.isOpen('removal', keypoint) ? 'removal' : null;
  }

  // The storypoint whose removal waits for a confirmation, among those of the keypoint.
  protected storypointInRemoval(keypoint: KeypointDto): string | null {
    const waiting = this.storypointsOf(keypoint).find((storypoint) =>
      this.isOpen('storypoint-removal', storypoint),
    );
    return waiting?.id ?? null;
  }

  protected open(kind: OpenSection['kind'], item: KeypointDto | StorypointDto): void {
    this.closeSection();
    this.openSection.set({ kind, itemId: item.id });
  }

  // After a refused save the page has not loaded anything yet, so it catches up here.
  protected closeSection(): void {
    const saveRefused = this.storyError() !== null;
    this.clearSection();
    if (saveRefused) {
      this.reload();
    }
  }

  private clearSection(): void {
    this.openSection.set(null);
    this.storyError.set(null);
  }

  // Not through run(): a refused save keeps the form open and loads nothing again.
  protected async saveStory(keypoint: KeypointDto, story: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.tourAuthoring.setLegStory(this.id(), keypoint.id, { story });
      this.clearSection();
      this.reload();
    } catch (failure) {
      this.storyError.set(serverMessage(failure, 'Could not save the story.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeStory(keypoint: KeypointDto): Promise<void> {
    this.clearSection();
    await this.run(
      () => this.tourAuthoring.removeLegStory(this.id(), keypoint.id),
      'Could not remove the story.',
    );
  }

  // The storypoints are not on the route, so nothing is measured again.
  protected async removeStorypoint(storypoint: StorypointDto): Promise<void> {
    this.clearSection();
    await this.run(
      () => this.tourAuthoring.removeStorypoint(this.id(), storypoint.id),
      'Could not remove the storypoint.',
    );
  }

  // The author confirms the removal only when a leg story or a storypoint disappears with the keypoint.
  protected async requestRemoval(list: KeypointDto[], keypoint: KeypointDto): Promise<void> {
    if (
      this.legsLosingStory(list, keypoint).length > 0 ||
      this.storypointsOf(keypoint).length > 0
    ) {
      this.open('keypoint-removal', keypoint);
      return;
    }
    await this.remove(keypoint);
  }

  // After a removal the page waits for the map to measure the remaining walking route; this is
  // the number of keypoints that route has. Null means nothing is waiting.
  private readonly pinCountAwaitingLength = signal<number | null>(null);

  protected async remove(keypoint: KeypointDto): Promise<void> {
    this.clearSection();
    const remaining = this.pins().length - 1;
    await this.run(async () => {
      await this.tourAuthoring.removeKeypoint(this.id(), keypoint.id);
      if (remaining < 2) {
        // Fewer than two keypoints have no route, so there is nothing to measure.
        await this.tourAuthoring.setLength(this.id(), { lengthKm: 0 });
      } else {
        this.pinCountAwaitingLength.set(remaining);
        // The server cleared the travel times, so they are measured again for the remaining keypoints.
        await this.startMeasuring(remaining);
      }
    }, 'Could not remove the keypoint.');
  }

  // While travel times are measured: how many keypoints the measured route goes through and
  // which transport modes are still to come, in order. Null when nothing is being measured.
  private readonly measurement = signal<{ pinCount: number; remaining: MapRouteMode[] } | null>(null);

  // The travel times measured so far in the current measurement.
  protected readonly measuredTimes = signal<MeasuredTransportTimeDto[]>([]);

  protected readonly measuring = computed(() => this.measurement() !== null);

  // The leg durations of the route on the map now. The map reports them only when its route
  // changes, so a measurement that starts on the mode already shown takes them from here.
  private latestLegSeconds: number[] | null = null;

  // The map measures only the mode on screen, so the page shows the modes one after another.
  protected async startMeasuring(pinCount = this.pins().length): Promise<void> {
    const firstModeShown = this.routeForm.mode().value() === this.modes[0];
    this.measuredTimes.set([]);
    this.measurement.set({ pinCount, remaining: [...this.modes] });
    this.routeForm.mode().value.set(this.modes[0]);
    if (firstModeShown) {
      await this.saveMeasuredLegs(this.latestLegSeconds);
    }
  }

  // The map reports the leg durations every time its route changes. Only those of the mode the
  // measurement waits for, through the expected keypoints, are kept.
  protected async saveMeasuredLegs(legSeconds: number[] | null): Promise<void> {
    this.latestLegSeconds = legSeconds;
    const waiting = this.measurement();
    const mode = this.routeForm.mode().value();
    if (
      legSeconds === null ||
      waiting === null ||
      waiting.remaining[0] !== mode ||
      legSeconds.length !== waiting.pinCount - 1
    ) {
      return;
    }
    // The map reports fractions of a second; the server takes whole seconds, at least one per leg.
    const wholeSeconds = legSeconds.map((seconds) => Math.max(1, Math.round(seconds)));
    this.measuredTimes.update((times) => [
      ...times,
      { transport: mode, legSeconds: wholeSeconds },
    ]);

    const remaining = waiting.remaining.slice(1);
    if (remaining.length > 0) {
      this.measurement.set({ ...waiting, remaining });
      this.routeForm.mode().value.set(remaining[0]);
      return;
    }
    await this.saveTransportTimes();
  }

  // Also used when a mode has no route on the map: the modes measured so far are saved.
  protected async saveTransportTimes(): Promise<void> {
    const times = this.measuredTimes();
    this.measurement.set(null);
    this.measuredTimes.set([]);
    this.routeForm.mode().value.set('Walking');
    await this.run(
      () => this.tourAuthoring.setTransportTimes(this.id(), { times }),
      'Could not save the travel times.',
    );
  }

  // The map reports a length every time its route changes. Only the first walking length
  // measured for the remaining keypoints after a removal is sent to the server.
  protected async saveMeasuredLength(lengthKm: number | null): Promise<void> {
    const waitingFor = this.pinCountAwaitingLength();
    if (
      lengthKm === null ||
      waitingFor === null ||
      this.pins().length !== waitingFor ||
      this.routeForm.mode().value() !== 'Walking'
    ) {
      return;
    }
    this.pinCountAwaitingLength.set(null);
    await this.run(
      () => this.tourAuthoring.setLength(this.id(), { lengthKm }),
      'Could not save the tour length.',
    );
  }

  protected async setVisibility(keypoint: KeypointDto): Promise<void> {
    await this.run(
      () =>
        this.tourAuthoring.setKeypointVisibility(this.id(), keypoint.id, !keypoint.publiclyVisible),
      'Could not change the visibility.',
    );
  }

  private async run(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.reload();
      this.pending.set(false);
    }
  }

  private reload(): void {
    if (this.storyError() !== null) {
      return;
    }
    this.tour.reload();
    this.keypoints.reload();
    this.storypoints.reload();
    this.removalAllowed.reload();
  }
}
