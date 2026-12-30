import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ScrapbookDto } from '../api/social-api-types';

@Injectable({ providedIn: 'root' })
export class ScrapbookArranging {
  private readonly http = inject(HttpClient);

  // The scrapbook is always saved as a whole.
  async arrange(dto: ScrapbookDto): Promise<void> {
    await firstValueFrom(this.http.put<void>('/api/social/scrapbook', dto));
  }
}
