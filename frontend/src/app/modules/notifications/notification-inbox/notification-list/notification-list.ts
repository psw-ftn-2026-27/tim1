import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Notifications } from '../../../../core/notifications/notifications';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { NotificationDto } from '../../api/notifications-api-types';
import { NotificationCard } from '../notification-card/notification-card';
import { NotificationInbox } from '../notification-inbox';

// How many cards "Učitaj još" adds. The page asks the server once for up to MAX_LOADED
// notifications and only shows more of them, so "Učitaj još" never reloads and keeps its place.
const SHOWN_STEP = 10;
// The server returns at most this many notifications in one request.
const MAX_LOADED = 100;

@Component({
  imports: [NotificationCard, RouterLink],
  selector: 'app-notification-list',
  styleUrl: './notification-list.scss',
  templateUrl: './notification-list.html',
})
export class NotificationList {
  private readonly notificationInbox = inject(NotificationInbox);
  private readonly liveNotifications = inject(Notifications);
  // How many live notifications the list already shows; a different count means a new one arrived.
  private shownReceived = this.liveNotifications.received();

  protected readonly unreadOnly = signal(false);
  protected readonly shownCount = signal(SHOWN_STEP);

  protected readonly notifications = httpResource<PageResult<NotificationDto>>(
    () => `/api/notifications?unreadOnly=${this.unreadOnly()}&page=1&pageSize=${MAX_LOADED}`,
  );

  protected readonly shown = computed(
    () => this.notifications.value()?.items.slice(0, this.shownCount()) ?? [],
  );

  protected readonly canLoadMore = computed(
    () => this.shownCount() < (this.notifications.value()?.items.length ?? 0),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // The card whose action the owning module refused, and the message it returned.
  protected readonly actionError = signal<{ notificationId: string; message: string } | null>(
    null,
  );

  constructor() {
    // effect: platform decision, only for this page. A notification that arrives live while the
    // page is open reloads the list. reload() keeps the shown cards while loading, so the list
    // does not jump to the top.
    effect(() => {
      const received = this.liveNotifications.received();
      if (received !== this.shownReceived) {
        this.shownReceived = received;
        this.notifications.reload();
      }
    });
  }

  protected toggleUnreadOnly(): void {
    this.unreadOnly.set(!this.unreadOnly());
    this.shownCount.set(SHOWN_STEP);
  }

  protected loadMore(): void {
    this.shownCount.set(this.shownCount() + SHOWN_STEP);
  }

  protected errorFor(notificationId: string): string | null {
    const failure = this.actionError();
    return failure?.notificationId === notificationId ? failure.message : null;
  }

  protected async markAsRead(notificationId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.notificationInbox.markAsRead(notificationId);
      this.notifications.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Notifikacija nije označena kao pročitana.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async markAllAsRead(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.notificationInbox.markAllAsRead();
      this.notifications.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Notifikacije nisu označene kao pročitane.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async resolveAction(notificationId: string, key: string): Promise<void> {
    this.pending.set(true);
    this.actionError.set(null);
    try {
      await this.notificationInbox.resolveAction(notificationId, key);
      this.notifications.reload();
    } catch (failure) {
      // The buttons stay, so the user can try again or choose the other action.
      this.actionError.set({
        notificationId,
        message: serverMessage(failure, 'Radnja nije izvršena.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(notificationId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.notificationInbox.delete(notificationId);
      this.notifications.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Notifikacija nije obrisana.'));
    } finally {
      this.pending.set(false);
    }
  }
}
