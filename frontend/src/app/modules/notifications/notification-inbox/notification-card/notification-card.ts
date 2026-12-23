import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDate } from '../../../../shared/util/format-date';
import { NotificationTypeIcon } from '../../../../shared/ui/notification-type-icon/notification-type-icon';
import { NotificationDto } from '../../api/notifications-api-types';

@Component({
  imports: [NotificationTypeIcon, RouterLink],
  selector: 'app-notification-card',
  styleUrl: './notification-card.scss',
  templateUrl: './notification-card.html',
})
export class NotificationCard {
  readonly notification = input.required<NotificationDto>();
  readonly disabled = input(false);
  // The message the owning module returned when it refused an action; shown under the buttons.
  readonly actionError = input<string | null>(null);

  // Both the check button and a click on an unread card mark it as read.
  readonly readClicked = output<string>();
  readonly deleteClicked = output<string>();
  // Emits the key of the chosen action.
  readonly actionClicked = output<string>();

  protected readonly formatDate = formatDate;

  protected readonly isUnread = computed(() => this.notification().readAt === null);

  // Buttons are offered only while no action has been chosen.
  protected readonly showActions = computed(
    () =>
      this.notification().actions.length > 0 && this.notification().resolvedActionKey === null,
  );

  // The label of the chosen action, for the grey badge; empty while none is chosen.
  protected readonly resolvedLabel = computed(() => {
    const key = this.notification().resolvedActionKey;
    const action = this.notification().actions.find((candidate) => candidate.key === key);
    return action?.label ?? '';
  });

  // A click on the card: routerLink opens the link (if there is one), and an unread
  // notification also becomes read.
  protected open(): void {
    if (this.isUnread()) {
      this.readClicked.emit(this.notification().id);
    }
  }
}
