// Poruke koje hub /hubs/notifications šalje okviru aplikacije. Ovo je mala kopija oblika sa
// servera (NotificationDto, NotificationActionDto, UnreadSummaryDto) samo za core/, jer core/
// ne sme da uvozi iz modula notifications. Promena na serveru menja i ovaj fajl (vidi README).

export type NotificationType = 'Payment' | 'Club' | 'Announcement' | 'Challenge' | 'Follow' | 'Partnership';

export type NotificationPriority = 'Normal' | 'High';

export interface NotificationActionDto {
  key: string;
  label: string;
}

// Događaj notificationReceived: nova ili spojena notifikacija
export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  text: string;
  link: string | null;
  priority: NotificationPriority;
  count: number;
  actions: NotificationActionDto[];
  createdAt: string;
  readAt: string | null;
  resolvedActionKey: string | null;
}

// Događaj unreadCountChanged, a isti oblik vraća i GET /api/notifications/unread-summary
export interface UnreadSummaryDto {
  count: number;
  hasHigh: boolean;
}
