import { DatePipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import {
  Component,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Map, type MapPin, type MapRouteRequest } from '../../../../shared/ui/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { CurrentPositionDto, TourExecutionDto } from '../../api/exploration-api-types';
import { currentPositionUrl } from '../../user-positioning/user-positioning';
import { TourExecuting } from '../tour-executing';

const CHECK_INTERVAL_MS = 10_000;

// A story the tourist opened on their own. Only the id is kept; the name and the text always come
// from the last loaded session.
interface OpenedStory {
  kind: 'leg' | 'storypoint';
  id: string;
}

// The one story on the screen. Only a story of the current leg cannot be closed.
interface ShownStory {
  title: string;
  text: string;
  storypointId: string | null;
  closable: boolean;
}

@Component({
  imports: [DatePipe, Map, RouterLink],
  selector: 'app-tour-session',
  styleUrl: './tour-session.scss',
  templateUrl: './tour-session.html',
})
export class TourSession {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  protected readonly signedIn = inject(Auth).isLoggedIn;

  readonly id = input.required<string>();

  protected readonly session = httpResource<TourExecutionDto>(
    () => this.signedIn() ? `/api/exploration/tour-executions/${this.id()}` : undefined,
  );

  // The tourist's saved position, only to show it on the map; the server reads it on its own.
  private readonly position = httpResource<CurrentPositionDto | null>(
    () => this.signedIn() ? currentPositionUrl : undefined,
  );

  // What was on the screen before the last reload, shown when that reload fails.
  private readonly previousSession = signal<TourExecutionDto | null>(null);
  private readonly previousPosition = signal<CurrentPositionDto | null>(null);

  protected readonly pending = signal(false);
  // The message of a failed command, with the session it belongs to. The tourist closes it.
  private readonly commandFailure = signal<{ sessionId: string; message: string } | null>(null);
  protected readonly checkProblem = signal<'no-position' | 'failed' | null>(null);

  private readonly openedStory = signal<OpenedStory | null>(null);
  // Storypoints discovered before this visit; null until the first successful check.
  private readonly earlierDiscoveredIds = signal<readonly string[] | null>(null);
  private readonly closedStorypointIds = signal<readonly string[]>([]);

  // Plain fields and not signals, because the timer reads them.
  private watchedSessionId: string | null = null;
  private runningCheck: Promise<void> | null = null;
  private ending = false;

  // The last loaded session, but never one of another address or of a signed-out user. A reloaded
  // one waits for the position's reload to end, because a new next keypoint makes a new map, and
  // that map fits its view only once.
  protected readonly shownSession = computed<TourExecutionDto | null>(() => {
    if (!this.signedIn()) return null;
    const previous = this.previousSession();
    const kept = previous?.id === this.id() ? previous : null;
    if (kept && this.position.isLoading()) return kept;
    return this.session.hasValue() ? this.session.value() : kept;
  });

  private readonly currentPosition = computed<CurrentPositionDto | null>(() => {
    if (!this.signedIn()) return null;
    return this.position.hasValue() ? this.position.value() : this.previousPosition();
  });

  private readonly activeSession = computed(() => {
    const session = this.shownSession();
    return session?.status === 'Active' ? session : null;
  });

  // Stays the same through every reload, so the timer that reads it is not restarted.
  private readonly activeSessionId = computed(() => this.activeSession()?.id ?? null);

  protected readonly commandError = computed(() => {
    const failure = this.commandFailure();
    return failure?.sessionId === this.id() ? failure.message : null;
  });

  protected readonly nextKeypoint = computed(() => {
    const session = this.shownSession();
    return session?.keypoints.find((k) => k.id === session.nextKeypointId) ?? null;
  });

  // Its place in the author's order, the same number as in the list of keypoints.
  private readonly nextKeypointNumber = computed(() => {
    const session = this.shownSession();
    return (session?.keypoints.findIndex((k) => k.id === session.nextKeypointId) ?? -1) + 1;
  });

  protected readonly reachedCount = computed(
    () => this.shownSession()?.keypoints.filter((k) => k.reached).length ?? 0,
  );

  protected readonly allReached = computed(
    () => this.shownSession()?.keypoints.every((k) => k.reached) ?? false,
  );

  private readonly waitingStorypoints = computed(() => {
    const session = this.activeSession();
    const earlier = this.earlierDiscoveredIds();
    if (!session || !earlier) return [];
    const closed = this.closedStorypointIds();
    return session.discoveredStorypoints.filter(
      (s) => !earlier.includes(s.id) && !closed.includes(s.id),
    );
  });

  // At most one story: the one the tourist opened, then the first storypoint that waits, then the
  // story of the current leg.
  protected readonly story = computed<ShownStory | null>(() => {
    const session = this.activeSession();
    if (!session) return null;

    const opened = this.openedStory();
    if (opened?.kind === 'leg') {
      const keypoint = session.keypoints.find((k) => k.id === opened.id);
      if (keypoint?.legStory) return this.legStory(keypoint.name, keypoint.legStory, true);
    }

    // One from an earlier walk has no id here: closing it must not keep it from opening by itself
    // when the tourist reaches it on this walk.
    const earlier = session.earlierStorypoints.find(
      (s) => opened?.kind === 'storypoint' && s.id === opened.id,
    );
    if (earlier) {
      return { title: earlier.name, text: earlier.story, storypointId: null, closable: true };
    }

    const storypoint =
      session.discoveredStorypoints.find((s) => opened?.kind === 'storypoint' && s.id === opened.id) ??
      this.waitingStorypoints()[0];
    if (storypoint) {
      return { title: storypoint.name, text: storypoint.story, storypointId: storypoint.id, closable: true };
    }

    const next = this.nextKeypoint();
    return next?.legStory ? this.legStory(next.name, next.legStory, false) : null;
  });

  // The stories the tourist may read again: those found on this walk, then those from earlier ones.
  protected readonly readableStorypoints = computed(() => {
    const session = this.activeSession();
    if (!session) return [];
    return [
      ...session.discoveredStorypoints.map((s) => ({ ...s, foundEarlier: false })),
      ...session.earlierStorypoints.map((s) => ({ ...s, foundEarlier: true })),
    ];
  });

  // The tourist's position, the next keypoint and, while the session is active, its storypoints.
  // Those found only on an earlier walk are pale until the tourist reaches them again.
  protected readonly pins = computed<MapPin[]>(() => {
    const pins: MapPin[] = [];
    const position = this.currentPosition();
    const next = this.nextKeypoint();
    const session = this.activeSession();
    if (position) pins.push({ latitude: position.latitude, longitude: position.longitude, kind: 'position' });
    if (next) pins.push({ ...next.location, kind: 'keypoint', number: this.nextKeypointNumber() });
    if (session) {
      pins.push(
        ...session.undiscoveredStorypointLocations.map((l): MapPin => ({ ...l, kind: 'storypoint' })),
        ...session.earlierStorypoints.map(
          (s): MapPin => ({
            ...s.location,
            kind: 'discovered-storypoint',
            label: `${s.name} · Otkriveno ranije`,
            emphasis: 'faded',
          }),
        ),
        ...session.discoveredStorypoints.map(
          (s): MapPin => ({ ...s.location, kind: 'discovered-storypoint', label: s.name }),
        ),
      );
    }
    return pins;
  });

  private readonly positionLatitude = computed(() => this.currentPosition()?.latitude ?? null);
  private readonly positionLongitude = computed(() => this.currentPosition()?.longitude ?? null);
  private readonly nextLatitude = computed(() => this.nextKeypoint()?.location.latitude ?? null);
  private readonly nextLongitude = computed(() => this.nextKeypoint()?.location.longitude ?? null);

  // A walking route from the tourist to the next keypoint, when both are known. It reads only the
  // four numbers, so it stays the same object until one of them changes and the public routing
  // service is not asked again after every check.
  protected readonly routeRequest = computed<MapRouteRequest | null>(() => {
    const fromLatitude = this.positionLatitude();
    const fromLongitude = this.positionLongitude();
    const toLatitude = this.nextLatitude();
    const toLongitude = this.nextLongitude();
    if (fromLatitude === null || fromLongitude === null || toLatitude === null || toLongitude === null) {
      return null;
    }
    return {
      points: [
        { latitude: fromLatitude, longitude: fromLongitude },
        { latitude: toLatitude, longitude: toLongitude },
      ],
      mode: 'Walking',
    };
  });

  // The map fits its view once, so a new key makes a new map: when the next keypoint changes and
  // when the position first appears. Empty until the first load of the position ends, well or not;
  // every later load has the status 'reloading'.
  protected readonly mapKeys = computed<string[]>(() => {
    if (this.position.status() === 'loading') return [];
    return [`${this.nextKeypoint()?.id ?? 'none'} ${this.currentPosition() !== null}`];
  });

  constructor() {
    // The timer lives outside the component tree. One timer follows the active session and stops
    // when the session ends or changes, the user signs out, or the page closes.
    effect((onCleanup) => {
      const sessionId = this.activeSessionId();
      if (!sessionId) return;

      this.watchedSessionId = sessionId;
      const check = () => this.startCheck(sessionId);
      // The first check waits for the effect to finish, so nothing it reads can restart the timer.
      const first = window.setTimeout(check);
      const timer = window.setInterval(check, CHECK_INTERVAL_MS);
      onCleanup(() => {
        window.clearTimeout(first);
        window.clearInterval(timer);
        this.forgetSession();
      });
    });
  }

  protected openLegStory(keypointId: string): void {
    // The story of the current leg is shown by itself when no storypoint waits. Opened as well, it
    // would get a close button that changes nothing.
    const shownByItself =
      keypointId === this.nextKeypoint()?.id && this.waitingStorypoints().length === 0;
    this.openStory(shownByItself ? null : { kind: 'leg', id: keypointId });
  }

  protected openStorypoint(storypointId: string): void {
    this.openStory({ kind: 'storypoint', id: storypointId });
  }

  // The buttons are under the map and the story is above it, so the page scrolls up to the story
  // once it is on the screen.
  private openStory(story: OpenedStory | null): void {
    this.openedStory.set(story);
    afterNextRender(() => document.getElementById('story')?.scrollIntoView({ block: 'start' }), {
      injector: this.injector,
    });
  }

  // A storypoint the tourist opened on their own and then closed does not wait any more either.
  protected closeStory(story: ShownStory): void {
    const storypointId = story.storypointId;
    if (storypointId !== null) {
      this.closedStorypointIds.update((ids) => [...ids, storypointId]);
    }
    this.openedStory.set(null);
  }

  protected dismissCommandError(): void {
    this.commandFailure.set(null);
  }

  protected async complete(): Promise<void> {
    await this.end((id) => this.tourExecuting.complete(id), 'Turu nije moguće završiti.');
  }

  protected async abandon(): Promise<void> {
    await this.end((id) => this.tourExecuting.abandon(id), 'Turu nije moguće napustiti.');
  }

  private legStory(keypointName: string, text: string, closable: boolean): ShownStory {
    return { title: `Put do tačke: ${keypointName}`, text, storypointId: null, closable };
  }

  private startCheck(sessionId: string): void {
    if (this.runningCheck || this.ending) return;
    this.runningCheck = this.checkPosition(sessionId);
  }

  private async checkPosition(sessionId: string): Promise<void> {
    try {
      await this.tourExecuting.checkPosition(sessionId);
      if (this.watchedSessionId !== sessionId) return;
      this.checkProblem.set(null);
      this.rememberEarlierDiscoveries();
      // While a command waits, it reloads the session itself once it is answered.
      if (!this.ending) this.refresh();
    } catch (failure) {
      if (this.watchedSessionId !== sessionId) return;
      const status = failure instanceof HttpErrorResponse ? failure.status : null;
      if (status === 400) {
        // The session ended somewhere else; the reloaded one says how.
        this.checkProblem.set(null);
        if (!this.ending) this.refresh();
      } else {
        // 404: the tourist has no saved position yet.
        this.checkProblem.set(status === 404 ? 'no-position' : 'failed');
      }
    } finally {
      this.runningCheck = null;
    }
  }

  // Runs before the reload, so what the first check itself discovers is still shown as new.
  private rememberEarlierDiscoveries(): void {
    if (this.earlierDiscoveredIds() !== null) return;
    this.earlierDiscoveredIds.set(this.shownSession()?.discoveredStorypoints.map((s) => s.id) ?? []);
  }

  private refresh(): void {
    this.previousSession.set(this.shownSession());
    this.previousPosition.set(this.currentPosition());
    this.session.reload();
    this.position.reload();
  }

  private forgetSession(): void {
    this.watchedSessionId = null;
    this.checkProblem.set(null);
    this.openedStory.set(null);
    this.earlierDiscoveredIds.set(null);
    this.closedStorypointIds.set([]);
    if (!this.ending) this.pending.set(false);
  }

  // Waits for the running check and allows no new one until the command is answered.
  private async end(command: (sessionId: string) => Promise<void>, fallback: string): Promise<void> {
    const sessionId = this.id();
    const tourId = this.shownSession()?.tourId;
    let succeeded = false;
    this.ending = true;
    this.pending.set(true);
    this.commandFailure.set(null);
    try {
      await this.runningCheck;
      await command(sessionId);
      succeeded = true;
      if (this.watchedSessionId === sessionId) {
        await this.router.navigate(['/exploration/tour', tourId, 'collection']);
      }
    } catch (failure) {
      this.commandFailure.set({ sessionId, message: serverMessage(failure, fallback) });
      this.refresh();
    } finally {
      this.ending = false;
      // After a success the buttons stay disabled until the collection is on the screen.
      this.pending.set(succeeded && this.watchedSessionId === sessionId);
    }
  }
}
