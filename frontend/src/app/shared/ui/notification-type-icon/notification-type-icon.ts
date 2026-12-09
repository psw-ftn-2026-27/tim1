import { Component, input } from '@angular/core';

// The icon of a notification type, so the user sees which part of the platform a
// notification comes from. Shared because both the notifications module (cards, settings)
// and the shell (toasts) show it; the type is passed as plain text.
@Component({
  selector: 'app-notification-type-icon',
  styleUrl: './notification-type-icon.scss',
  templateUrl: './notification-type-icon.html',
})
export class NotificationTypeIcon {
  readonly type = input.required<string>();
}
