import { httpResource } from '@angular/common/http';
import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { TourStoryCollectionDto } from '../../api/exploration-api-types';
import { CollectedStories } from '../collected-stories/collected-stories';

@Component({
  imports: [CollectedStories, RouterLink],
  selector: 'app-tour-story-collection',
  styleUrl: './tour-story-collection.scss',
  templateUrl: './tour-story-collection.html',
})
export class TourStoryCollection {
  protected readonly signedIn = inject(Auth).isLoggedIn;

  // The id of the tour: this page shows what was found in all its ended sessions.
  readonly id = input.required<string>();

  protected readonly collection = httpResource<TourStoryCollectionDto>(
    () => this.signedIn() ? `/api/exploration/tour-executions/tours/${this.id()}/collection` : undefined,
  );
}
