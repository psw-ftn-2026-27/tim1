import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { form, FormField, max, maxLength, min } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import {
  defaultPostcardFrame,
  postcardFrames,
  PostcardPreview,
} from '../../../../shared/ui/postcard-preview/postcard-preview';
import { serverMessage } from '../../../../shared/util/server-message';
import { PostcardDto, PostcardFrame, TourRewardStatusDto } from '../../api/games-api-types';
import { postcardPhotoUrl, Postcards } from '../postcards';

@Component({
  selector: 'app-postcard-page',
  imports: [FormField, PostcardPreview, RouterLink],
  templateUrl: './postcard-page.html',
  styleUrl: './postcard-page.scss',
})
export class PostcardPage {
  private readonly auth = inject(Auth);
  private readonly postcards = inject(Postcards);
  readonly sessionId = input.required<string>();
  protected readonly signedIn = this.auth.isLoggedIn;
  protected readonly photoUrl = postcardPhotoUrl;
  protected readonly frameOptions = postcardFrames;

  private readonly ownerId = computed(() => this.auth.user()?.id ?? null);
  private readonly editorScope = computed(() => {
    const ownerId = this.ownerId();
    return ownerId === null ? null : { ownerId, sessionId: this.sessionId() };
  });

  protected readonly reward = httpResource<TourRewardStatusDto>(() => {
    const scope = this.editorScope();
    return scope ? { url: `/api/games/tour-rewards/${scope.sessionId}` } : undefined;
  });
  protected readonly postcard = httpResource<PostcardDto>(() =>
    this.reward.hasValue() && this.reward.value().reward
      ? `/api/games/postcards/${this.sessionId()}`
      : undefined,
  );
  protected readonly noPostcard = computed(() => {
    const failure = this.postcard.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });
  protected readonly loadError = computed(() =>
    serverMessage(this.reward.error(), 'Nismo uspeli da učitamo podatke o turi.'),
  );

  protected readonly draft = linkedSignal(() => {
    const scope = this.editorScope();
    const saved = scope && this.postcard.hasValue() && this.postcard.value().sessionId === scope.sessionId
      ? this.postcard.value()
      : null;
    const tourId = saved?.tourId ?? (this.reward.hasValue() ? this.reward.value().tourId : '');
    return {
      photoId: saved?.photoId ?? null,
      horizontalOffset: saved?.horizontalOffset ?? 0,
      verticalOffset: saved?.verticalOffset ?? 0,
      zoom: saved?.zoom ?? 1,
      message: saved?.message ?? '',
      frameDesign: saved?.frameDesign ?? defaultPostcardFrame(tourId),
    };
  });
  protected readonly designForm = form(this.draft, (path) => {
    min(path.horizontalOffset, -1);
    max(path.horizontalOffset, 1);
    min(path.verticalOffset, -1);
    max(path.verticalOffset, 1);
    min(path.zoom, 1);
    max(path.zoom, 3);
    maxLength(path.message, 160);
  });

  protected readonly editing = linkedSignal({ source: this.editorScope, computation: () => false });
  protected readonly saving = linkedSignal({ source: this.editorScope, computation: () => false });
  protected readonly uploading = linkedSignal({ source: this.editorScope, computation: () => false });
  protected readonly working = computed(() => this.saving() || this.uploading());
  protected readonly saveError = linkedSignal({ source: this.editorScope, computation: (): string | null => null });
  protected readonly uploadError = linkedSignal({ source: this.editorScope, computation: (): string | null => null });
  protected readonly savedNotice = linkedSignal({ source: this.editorScope, computation: () => false });

  protected edit(): void {
    this.savedNotice.set(false);
    this.editing.set(true);
  }

  protected cancel(saved: PostcardDto): void {
    this.designForm().reset({
      photoId: saved.photoId,
      horizontalOffset: saved.horizontalOffset,
      verticalOffset: saved.verticalOffset,
      zoom: saved.zoom,
      message: saved.message,
      frameDesign: saved.frameDesign ?? defaultPostcardFrame(saved.tourId),
    });
    this.saveError.set(null);
    this.uploadError.set(null);
    this.editing.set(false);
  }

  protected async upload(event: Event): Promise<void> {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    picker.value = '';
    const scope = this.editorScope();
    if (!file || !scope || this.working()) return;

    this.uploading.set(true);
    this.uploadError.set(null);
    try {
      const photoId = await this.postcards.uploadPhoto(file);
      if (this.editorScope() === scope) {
        this.draft.update((draft) => ({ ...draft, photoId }));
      }
    } catch (failure) {
      if (this.editorScope() === scope) {
        this.uploadError.set(serverMessage(failure, 'Fotografija nije poslata. Pokušaj ponovo.'));
      }
    } finally {
      if (this.editorScope() === scope) this.uploading.set(false);
    }
  }

  protected useNeutralArtwork(): void {
    this.uploadError.set(null);
    this.draft.update((draft) => ({ ...draft, photoId: null }));
  }

  protected selectFrame(frameDesign: PostcardFrame): void {
    this.draft.update((draft) => ({ ...draft, frameDesign }));
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    const scope = this.editorScope();
    if (!scope || this.working() || !this.designForm().valid()) return;

    this.saving.set(true);
    this.saveError.set(null);
    try {
      await this.postcards.save(scope.sessionId, this.draft());
      if (this.editorScope() === scope) {
        this.editing.set(false);
        this.savedNotice.set(true);
        this.postcard.reload();
      }
    } catch (failure) {
      if (this.editorScope() === scope) {
        this.saveError.set(serverMessage(failure, 'Razglednica nije sačuvana. Pokušaj ponovo.'));
      }
    } finally {
      if (this.editorScope() === scope) this.saving.set(false);
    }
  }
}
