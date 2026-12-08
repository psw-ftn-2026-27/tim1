import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetTypeEnabledDto } from '../api/notifications-api-types';

@Injectable({ providedIn: 'root' })
export class NotificationPreferences {
  private readonly http = inject(HttpClient);

  async setTypeEnabled(dto: SetTypeEnabledDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/notifications/preferences', dto));
  }
}
