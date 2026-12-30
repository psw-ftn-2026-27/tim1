import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth/auth';
import { EmailConfirmationBanner } from './core/auth/email-confirmation-banner/email-confirmation-banner';
import { Analytics } from './core/analytics/analytics';
import { GlobalSearch } from './core/search/global-search/global-search';
import { Consent } from './core/consent/consent';
import { ConsentBanner } from './core/consent/consent-banner/consent-banner';
import { NotificationToasts } from './core/notifications/notification-toasts/notification-toasts';
import { Notifications } from './core/notifications/notifications';
import { UserLink } from './shared/ui/user-link/user-link';

@Component({
  imports: [ConsentBanner, EmailConfirmationBanner, GlobalSearch, NotificationToasts, RouterLink, RouterLinkActive, RouterOutlet, UserLink],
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
}
