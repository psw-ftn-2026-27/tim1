import { Component, input } from '@angular/core';
import { CollectionKeypointDto } from '../../api/exploration-api-types';

// The stories of a collection in the order of the tour, for one session or for all of them.
@Component({
  selector: 'app-collected-stories',
  styleUrl: './collected-stories.scss',
  templateUrl: './collected-stories.html',
})
export class CollectedStories {
  readonly keypoints = input.required<CollectionKeypointDto[]>();
}
