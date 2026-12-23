import { Routes } from '@angular/router';
import { NotificationList } from './notification-inbox/notification-list/notification-list';
import { NotificationSettings } from './notification-preferences/notification-settings/notification-settings';

export const notificationsRoutes: Routes = [
  { path: '', component: NotificationList },
  { path: 'settings', component: NotificationSettings },
];
