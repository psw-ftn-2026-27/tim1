import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateFoodPlaceDto } from '../api/games-api-types';

@Injectable({ providedIn: 'root' })
export class FoodPlaceManagement {
  private readonly http = inject(HttpClient);

  async create(dto: CreateFoodPlaceDto): Promise<string> {
    return firstValueFrom(this.http.post<string>('/api/games/food-places', dto));
  }

  // The backend serves this from its ChallengeImages group; it lives here because this group's
  // form uploads the photo. The field name is the one the controller binds (IFormFile file).
  async uploadImage(file: File): Promise<string> {
    const body = new FormData();
    body.append('file', file);
    return firstValueFrom(this.http.post<string>('/api/games/images', body));
  }
}
