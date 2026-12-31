import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  signal,
} from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth/auth';
import { EmailConfirmationBanner } from './core/auth/email-confirmation-banner/email-confirmation-banner';
import { Analytics } from './core/analytics/analytics';
import { GlobalSearch } from './core/search/global-search/global-search';
import { Consent } from './core/consent/consent';
import { ConsentBanner } from './core/consent/consent-banner/consent-banner';
import { NotificationToasts } from './core/notifications/notification-toasts/notification-toasts';
import { Notifications } from './core/notifications/notifications';
import { showPress } from './core/press-effect';

@Component({
  imports: [
    ConsentBanner,
    EmailConfirmationBanner,
    GlobalSearch,
    NotificationToasts,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  host: {
    '(document:pointerdown)': 'showPress($event)',
    '(document:click)': 'press($event)',
    '(document:keydown.escape)': 'closeMenu()',
    '(window:popstate)': 'menuOpen.set(false)',
  },
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(Auth);
  protected readonly consent = inject(Consent);
  protected readonly notifications = inject(Notifications);
  // Samo se stvara, da bi počeo da prati izbor i navigaciju
  private readonly analytics = inject(Analytics);

  // Broj na zvonu: iznad 9 piše „9+“, a bez nepročitanih nema broja
  protected readonly bellCount = computed(() => {
    const count = this.notifications.unreadCount();
    if (count === 0) {
      return '';
    }
    return count > 9 ? '9+' : `${count}`;
  });

  protected readonly bellLabel = computed(() => {
    const count = this.notifications.unreadCount();
    return count === 0 ? 'Notifikacije' : `Notifikacije, nepročitanih: ${count}`;
  });

  // Meni preko celog ekrana na telefonu. Otvaranje dodaje korak u istoriju, da ga „Nazad" zatvori.
  protected readonly menuOpen = signal(false);

  // Zaglavlje preko naslovne slike početne ('over'), sklonjeno ('hidden') ili vraćeno ('shown').
  // Druge strane ne zavise od toga: stil važi samo dok je početna na ekranu.
  protected readonly headerPlace = signal<'over' | 'hidden' | 'shown'>('over');

  protected readonly showPress = showPress;

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroyRef = inject(DestroyRef);

  constructor() {
    afterNextRender(() => this.followScroll());
  }

  protected toggleMenu(): void {
    if (this.menuOpen()) {
      this.closeMenu();
    } else {
      history.pushState(history.state, '');
      this.menuOpen.set(true);
    }
  }

  protected closeMenu(): void {
    if (this.menuOpen()) history.back();
  }

  // Klik na vezu u meniju zatvara meni; ostalo je prikaz pritiska za tastaturu.
  protected press(event: MouseEvent): void {
    showPress(event);
    if (event.target instanceof Element && event.target.closest('.header-panel a')) {
      this.menuOpen.set(false);
    }
  }

  // Nadole se zaglavlje skloni, nagore se vrati, a miš uz gornju ivicu ga spusti. Linija na dnu
  // zaglavlja pokazuje dokle se stiglo.
  private followScroll(): void {
    const progress = this.host.nativeElement.querySelector<HTMLElement>('.header-progress');
    const overHero = () => window.scrollY < window.innerHeight * 0.55;
    let lastY = window.scrollY;
    let travelled = 0;

    const onScroll = () => {
      const y = window.scrollY;
      const step = y - lastY;
      lastY = y;
      travelled = step > 0 === travelled > 0 ? travelled + step : step;
      const length = Math.max(1, document.documentElement.scrollHeight - window.innerHeight);
      progress?.style.setProperty('transform', `scaleX(${Math.min(1, y / length)})`);

      if (overHero()) this.headerPlace.set('over');
      else if (travelled < -10) this.headerPlace.set('shown');
      else if (travelled > 14 || this.headerPlace() === 'over') this.headerPlace.set('hidden');
    };
    const onPointer = (event: PointerEvent) => {
      if (event.pointerType === 'mouse' && event.clientY < 12 && !overHero()) {
        this.headerPlace.set('shown');
      }
    };

    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('pointermove', onPointer, { passive: true });
    this.destroyRef.onDestroy(() => {
      window.removeEventListener('scroll', onScroll);
      window.removeEventListener('pointermove', onPointer);
    });
  }
}
