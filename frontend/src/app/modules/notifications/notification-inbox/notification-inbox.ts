import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

const BASE_URL = '/api/notifications';

@Injectable({ providedIn: 'root' })
export class NotificationInbox {
  private readonly http = inject(HttpClient);

  async markAsRead(notificationId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/${notificationId}/read`, {}));
  }

  async markAllAsRead(): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BASE_URL}/read-all`, {}));
  }

  async resolveAction(notificationId: string, key: string): Promise<void> {
    await firstValueFrom(
      this.http.post<void>(`${BASE_URL}/${notificationId}/actions/${encodeURIComponent(key)}`, {}),
    );
  }

  async delete(notificationId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BASE_URL}/${notificationId}`));
  }
}
