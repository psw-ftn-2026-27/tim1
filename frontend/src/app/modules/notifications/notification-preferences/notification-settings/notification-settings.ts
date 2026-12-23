import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NotificationTypeIcon } from '../../../../shared/ui/notification-type-icon/notification-type-icon';
import { serverMessage } from '../../../../shared/util/server-message';
import { NotificationTypePreferenceDto } from '../../api/notifications-api-types';
import { NotificationPreferences } from '../notification-preferences';

@Component({
  imports: [NotificationTypeIcon, RouterLink],
  selector: 'app-notification-settings',
  styleUrl: './notification-settings.scss',
  templateUrl: './notification-settings.html',
})
export class NotificationSettings {
  private readonly notificationPreferences = inject(NotificationPreferences);

  protected readonly preferences = httpResource<NotificationTypePreferenceDto[]>(
    () => '/api/notifications/preferences',
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // A switch saves at once, so there is no "Save" button.
  protected async toggle(preference: NotificationTypePreferenceDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.notificationPreferences.setTypeEnabled({
        type: preference.type,
        enabled: !preference.enabled,
      });
      this.preferences.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Podešavanje nije sačuvano.'));
    } finally {
      this.pending.set(false);
    }
  }
}
