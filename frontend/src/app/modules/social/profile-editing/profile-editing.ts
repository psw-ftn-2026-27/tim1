import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { EditProfileDto } from '../api/social-api-types';

const BASE_URL = '/api/social/profiles/mine';

@Injectable({ providedIn: 'root' })
export class ProfileEditing {
  private readonly http = inject(HttpClient);

  async uploadPicture(file: File): Promise<string> {
    const body = new FormData();
    body.append('file', file);
    return firstValueFrom(this.http.post<string>(`${BASE_URL}/pictures`, body));
  }

  async edit(dto: EditProfileDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(BASE_URL, dto));
  }
}
