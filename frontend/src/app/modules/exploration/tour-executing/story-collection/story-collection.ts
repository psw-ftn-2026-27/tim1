import { httpResource } from '@angular/common/http';
import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { StoryCollectionDto } from '../../api/exploration-api-types';
import { CollectedStories } from '../collected-stories/collected-stories';

@Component({
  imports: [CollectedStories, RouterLink],
  selector: 'app-story-collection',
  styleUrl: './story-collection.scss',
  templateUrl: './story-collection.html',
})
export class StoryCollection {
  protected readonly signedIn = inject(Auth).isLoggedIn;

  // The id of the session: this page shows what was found by the time it ended.
  readonly id = input.required<string>();

  protected readonly collection = httpResource<StoryCollectionDto>(
    () => this.signedIn() ? `/api/exploration/tour-executions/${this.id()}/collection` : undefined,
  );
}
