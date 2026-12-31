import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class VenueNoticeReviewing {
  private readonly http = inject(HttpClient);

  async confirm(noticeId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/hospitality/venues/mine/notices/${noticeId}/confirm`, {}));
  }

  async reject(noticeId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/hospitality/venues/mine/notices/${noticeId}/reject`, {}));
  }
}
