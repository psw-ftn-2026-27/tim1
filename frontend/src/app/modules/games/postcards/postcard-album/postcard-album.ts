import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { PostcardPreview } from '../../../../shared/ui/postcard-preview/postcard-preview';
import { serverMessage } from '../../../../shared/util/server-message';
import { PostcardDto } from '../../api/games-api-types';
import { postcardPhotoUrl } from '../postcards';

@Component({
  selector: 'app-postcard-album',
  imports: [PostcardPreview, RouterLink],
  templateUrl: './postcard-album.html',
  styleUrl: './postcard-album.scss',
})
export class PostcardAlbum {
  protected readonly signedIn = inject(Auth).isLoggedIn;
  protected readonly photoUrl = postcardPhotoUrl;
  private readonly pageSize = 12;
  protected readonly page = signal(1);
  protected readonly album = httpResource<PageResult<PostcardDto>>(() =>
    this.signedIn()
      ? { url: '/api/games/postcards', params: { page: this.page(), pageSize: this.pageSize } }
      : undefined,
  );
  protected readonly loadError = computed(() =>
    serverMessage(this.album.error(), 'Nismo uspeli da učitamo tvoj album.'),
  );
  protected readonly totalPages = computed(() =>
    this.album.hasValue() ? Math.ceil(this.album.value().totalCount / this.pageSize) : 0,
  );
}
