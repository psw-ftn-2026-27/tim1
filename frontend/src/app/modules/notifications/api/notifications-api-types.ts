export type NotificationType = 'Payment' | 'Club' | 'Announcement' | 'Challenge' | 'Follow' | 'Partnership';

export type NotificationPriority = 'Normal' | 'High';

export interface NotificationActionDto {
  key: string;
  label: string;
}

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

export interface UnreadSummaryDto {
  count: number;
  hasHigh: boolean;
}

export interface NotificationTypePreferenceDto {
  type: NotificationType;
  enabled: boolean;
  mandatory: boolean;
}

export interface SetTypeEnabledDto {
  type: NotificationType;
  enabled: boolean;
}
