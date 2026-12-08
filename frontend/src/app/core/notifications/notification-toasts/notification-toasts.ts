import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NotificationTypeIcon } from '../../../shared/ui/notification-type-icon/notification-type-icon';
import { Notifications } from '../notifications';

// Toastovi notifikacija stiglih uživo, u gornjem desnom uglu ekrana
@Component({
  imports: [NotificationTypeIcon, RouterLink],
  selector: 'app-notification-toasts',
  templateUrl: './notification-toasts.html',
  styleUrl: './notification-toasts.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationToasts {
  protected readonly notifications = inject(Notifications);
}
