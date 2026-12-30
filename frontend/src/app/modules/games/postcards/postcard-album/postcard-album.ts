import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PostcardDto } from '../../api/games-api-types';
import { PostcardPreview } from '../postcard-preview/postcard-preview';

@Component({
  selector: 'app-postcard-album',
  imports: [PostcardPreview, RouterLink],
  templateUrl: './postcard-album.html',
  styleUrl: './postcard-album.scss',
})
export class PostcardAlbum {
  protected readonly signedIn = inject(Auth).isLoggedIn;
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
