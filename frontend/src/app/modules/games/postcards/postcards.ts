import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SavePostcardDto } from '../api/games-api-types';

export function postcardPhotoUrl(photoId: string | null): string | null {
  return photoId === null ? null : `/api/games/postcards/photos/${photoId}`;
}

@Injectable({ providedIn: 'root' })
export class Postcards {
  private readonly http = inject(HttpClient);

  save(sessionId: string, design: SavePostcardDto): Promise<string> {
    return firstValueFrom(this.http.put<string>(`/api/games/postcards/${sessionId}`, design));
  }

  uploadPhoto(file: File): Promise<string> {
    const data = new FormData();
    data.append('file', file);
    return firstValueFrom(this.http.post<string>('/api/games/postcards/photos', data));
  }
}
